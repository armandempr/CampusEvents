using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using CampusEvents.Controllers;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace CampusEvents.Tests;

// only exists in the test project, a controlled unexpected fault for the 500 checks
[ApiController]
[Route("__test-only/fault")]
[AllowAnonymous]
public sealed class TestOnlyFaultController : ControllerBase
{
	[HttpGet]
	public IActionResult Index()
	{
		throw new InvalidOperationException("Controlled test fault Server=secret;Password=hunter2");
	}
}

// keeps every log line in memory so the tests can read what was recorded
public sealed class CaptureLoggerProvider : ILoggerProvider
{
	public ConcurrentQueue<string> Entries { get; } = new();

	public ILogger CreateLogger(string categoryName) => new CaptureLogger(categoryName, Entries);

	public void Dispose()
	{
	}

	private sealed class CaptureLogger(string category, ConcurrentQueue<string> entries) : ILogger
	{
		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

		public bool IsEnabled(LogLevel logLevel) => true;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
			Func<TState, Exception?, string> formatter)
		{
			var text = formatter(state, exception);

			// structured values too, not only the message text
			if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
			{
				text += " | " + string.Join("; ", pairs.Select(pair => $"{pair.Key}={pair.Value}"));
			}

			entries.Enqueue($"{category}: {text}");
		}
	}
}

public class HardeningHttpTests
{
	private const string OwnerEmail = "owner@example.test";
	private const string ParticipantEmail = "participant@example.test";
	private const string AdminEmail = "admin@example.test";
	private const string Password = "CampusTestPassword1!";

	private static FakeTimeProvider FixedClock()
	{
		var clock = new FakeTimeProvider(new DateTimeOffset(2026, 4, 15, 16, 0, 0, TimeSpan.Zero));
		clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("CemsFixedUtcMinus4", TimeSpan.FromHours(-4),
			"CEMS fixed UTC-04 test zone", "CEMS fixed UTC-04 test zone"));
		return clock;
	}

	private static WebApplicationFactory<Program> CreateHost(IsolatedSqlServerDatabase database, int permitLimit = 1000,
		int windowSeconds = 60, CaptureLoggerProvider? capture = null)
	{
		return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
		{
			builder.UseEnvironment("Testing");
			builder.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
			builder.UseSetting("RateLimiting:AccountPost:PermitLimit", permitLimit.ToString());
			builder.UseSetting("RateLimiting:AccountPost:WindowSeconds", windowSeconds.ToString());

			string solutionRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
			builder.UseContentRoot(Path.Combine(solutionRoot, "src", "CampusEvents"));
			builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
			{
				["ConnectionStrings:DefaultConnection"] = database.ConnectionString
			}));

			if (capture is not null)
			{
				builder.ConfigureLogging(logging =>
				{
					logging.ClearProviders();
					logging.AddProvider(capture);
					logging.AddFilter("Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware", LogLevel.Information);
					logging.AddFilter("CampusEvents", LogLevel.Information);
				});
			}

			builder.ConfigureTestServices(services =>
			{
				services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
				services.RemoveAll<ApplicationDbContext>();
				services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(database.ConnectionString));
				services.RemoveAll<TimeProvider>();
				services.AddSingleton<TimeProvider>(FixedClock());

				// makes the test-only fault endpoint part of this host
				services.AddControllersWithViews()
					.AddApplicationPart(typeof(TestOnlyFaultController).Assembly);
			});
		});
	}

	private static HttpClient Browser(WebApplicationFactory<Program> host)
	{
		return host.CreateClient(new WebApplicationFactoryClientOptions
		{
			AllowAutoRedirect = false,
			HandleCookies = true,
			BaseAddress = new Uri("https://localhost")
		});
	}

	private static async Task<string> TokenAsync(HttpClient browser, string path)
	{
		var response = await browser.GetAsync(path);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		var html = await response.Content.ReadAsStringAsync();
		var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
		Assert.True(match.Success);
		return WebUtility.HtmlDecode(match.Groups[1].Value);
	}

	private static async Task<HttpResponseMessage> PostAsync(HttpClient browser, string path, string tokenPath,
		Dictionary<string, string>? fields = null)
	{
		fields ??= new Dictionary<string, string>();
		fields["__RequestVerificationToken"] = await TokenAsync(browser, tokenPath);
		return await browser.PostAsync(path, new FormUrlEncodedContent(fields));
	}

	private static async Task SignInAsync(HttpClient browser, string email)
	{
		var response = await PostAsync(browser, "/Account/Login", "/Account/Login", new Dictionary<string, string>
		{
			["Email"] = email, ["Password"] = Password, ["ReturnUrl"] = "/Events/Manage"
		});
		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
	}

	// owner organizer, participant and an administrator only account
	private static async Task<(string ownerId, string participantId, string adminId)> AccountsAsync(
		WebApplicationFactory<Program> host)
	{
		using var scope = host.Services.CreateScope();
		var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
		Assert.True((await roles.CreateAsync(new IdentityRole(RoleNames.Organizer))).Succeeded);
		Assert.True((await roles.CreateAsync(new IdentityRole(RoleNames.Administrator))).Succeeded);

		async Task<string> Add(string email, string? role)
		{
			var user = new ApplicationUser { UserName = email, Email = email, DisplayName = email };
			Assert.True((await users.CreateAsync(user, Password)).Succeeded);
			if (role is not null) Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
			return user.Id;
		}

		return (await Add(OwnerEmail, RoleNames.Organizer), await Add(ParticipantEmail, null),
			await Add(AdminEmail, RoleNames.Administrator));
	}

	private static async Task<int> EventAsync(IsolatedSqlServerDatabase database, string ownerId, EventStatus status)
	{
		await using var db = database.CreateContext();
		var category = new Category { Name = "Academic" };
		db.Categories.Add(category);
		await db.SaveChangesAsync();
		var item = new Event
		{
			Title = "Hardening Event", Description = "Existing description", Location = "Library Room 7",
			CategoryId = category.Id, StartDateTime = new DateTime(2026, 5, 1, 10, 0, 0),
			EndDateTime = new DateTime(2026, 5, 1, 12, 0, 0), Capacity = 30,
			CreatedAt = new DateTime(2026, 4, 1, 9, 0, 0), OrganizerId = ownerId, Status = status
		};
		db.Events.Add(item);
		await db.SaveChangesAsync();
		return item.Id;
	}

	// ---------- account request limits ----------

	[Fact]
	public void RateLimitPolicy_IsOnAccountPostsOnly()
	{
		static bool Limited(Type type, string action) => type.GetMethods()
			.Where(method => method.Name == action && method.GetCustomAttributes<HttpPostAttribute>().Any())
			.All(method => method.GetCustomAttributes<EnableRateLimitingAttribute>()
				.Any(attribute => attribute.PolicyName == "account-post"));

		Assert.False(Limited(typeof(AccountController), nameof(AccountController.Login)));
		Assert.True(Limited(typeof(AccountController), nameof(AccountController.Register)));
		Assert.False(typeof(RegistrationsController).GetMethod(nameof(RegistrationsController.Register))!
			.GetCustomAttributes<EnableRateLimitingAttribute>().Any());
	}

	[Fact]
	public async Task AccountPosts_AllowedThenRefusedWith429ThenRecover()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database, permitLimit: 3, windowSeconds: 3);
		using var browser = Browser(host);

		// stage 1, requests inside the budget get the normal sign in answer
		for (var i = 0; i < 3; i++)
		{
			var allowed = await PostAsync(browser, "/Account/Login", "/Account/Login", new Dictionary<string, string>
			{
				["Email"] = "nobody@example.test", ["Password"] = "WrongPassword1"
			});
			Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
			Assert.Contains("Invalid login attempt.", await allowed.Content.ReadAsStringAsync());
		}

		// stage 2, budget gone
		var refused = await PostAsync(browser, "/Account/Login", "/Account/Login", new Dictionary<string, string>
		{
			["Email"] = "nobody@example.test", ["Password"] = "WrongPassword1"
		});
		Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
		Assert.Contains("Too many attempts", await refused.Content.ReadAsStringAsync());
		Assert.True(refused.Headers.Contains("Retry-After"));

		// stage 3, register has its own budget so it still works, then runs out and creates nothing
		for (var i = 0; i < 3; i++)
		{
			var created = await PostAsync(browser, "/Account/Register", "/Account/Register", RegisterFields($"new{i}@example.test"));
			Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
		}
		var blocked = await PostAsync(browser, "/Account/Register", "/Account/Register", RegisterFields("blocked@example.test"));
		Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
		await using (var db = database.CreateContext())
		{
			Assert.False(await db.Users.AnyAsync(user => user.Email == "blocked@example.test"));
			Assert.Equal(3, await db.Users.CountAsync());
		}

		// stage 4, after the window the form works again
		await Task.Delay(TimeSpan.FromSeconds(3.5));
		var recovered = await PostAsync(browser, "/Account/Login", "/Account/Login", new Dictionary<string, string>
		{
			["Email"] = "nobody@example.test", ["Password"] = "WrongPassword1"
		});
		Assert.Equal(HttpStatusCode.OK, recovered.StatusCode);
	}

	private static Dictionary<string, string> RegisterFields(string email) => new()
	{
		["DisplayName"] = "Test Student", ["Email"] = email, ["Password"] = Password, ["ConfirmPassword"] = Password
	};

	// ---------- generic error page and metadata only logging ----------

	[Fact]
	public async Task UnexpectedFault_ShowsGenericErrorWithStatus500()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database);
		using var browser = Browser(host);

		foreach (var path in new[] { "/__test-only/fault", "/Home/Error" })
		{
			var response = await browser.GetAsync(path);
			Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
			var html = await response.Content.ReadAsStringAsync();
			Assert.Contains("Something went wrong", html);
			Assert.Contains("Return to Events", html);
			Assert.Contains("Reference:", html);
			Assert.DoesNotContain("InvalidOperationException", html);
			Assert.DoesNotContain("Controlled test fault", html);
			Assert.DoesNotContain("hunter2", html);
			Assert.DoesNotContain("StackTrace", html, StringComparison.OrdinalIgnoreCase);
			Assert.DoesNotContain(".cs:line", html);
		}

		// expected refusals keep their own responses
		Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/Admin")).StatusCode);
		Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/Events/Details/99999")).StatusCode);
	}

	[Fact]
	public async Task HttpLogging_RecordsMetadataOnly_For200_429_And_500()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		var capture = new CaptureLoggerProvider();
		using var host = CreateHost(database, permitLimit: 1, windowSeconds: 60, capture);
		using var browser = Browser(host);

		const string secretPassword = "DistinctSecretPw9!";
		const string secretQuery = "distinctsecretquery";

		Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/Events?search={secretQuery}")).StatusCode);

		// first login post uses the one permit, the second is refused with 429
		string token = "";
		for (var i = 0; i < 2; i++)
		{
			token = await TokenAsync(browser, "/Account/Login");
			var response = await browser.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
			{
				["Email"] = "nobody@example.test", ["Password"] = secretPassword, ["__RequestVerificationToken"] = token
			}));
			Assert.Equal(i == 0 ? HttpStatusCode.OK : HttpStatusCode.TooManyRequests, response.StatusCode);
		}

		Assert.Equal(HttpStatusCode.InternalServerError, (await browser.GetAsync("/__test-only/fault")).StatusCode);

		var http = capture.Entries.Where(entry => entry.StartsWith("Microsoft.AspNetCore.HttpLogging")).ToList();
		Assert.Contains(http, entry => entry.Contains("GET") && entry.Contains("/Events") && entry.Contains("200"));
		Assert.Contains(http, entry => entry.Contains("POST") && entry.Contains("/Account/Login") && entry.Contains("429"));
		Assert.Contains(http, entry => entry.Contains("/__test-only/fault") && entry.Contains("500"));
		Assert.All(http, entry => Assert.Contains("Duration", entry));

		var everything = string.Join("\n", capture.Entries);
		Assert.DoesNotContain(secretPassword, everything);
		Assert.DoesNotContain(secretQuery, everything);
		Assert.DoesNotContain(token, everything);
		Assert.DoesNotContain("Cookie", everything, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("hunter2", everything);
		Assert.DoesNotContain("Server=secret", everything);
	}

	// ---------- security events ----------

	[Fact]
	public async Task SecurityEvents_RecordIdsOnly_AndForeignRosterLeaksNothing()
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		var capture = new CaptureLoggerProvider();
		using var host = CreateHost(database, capture: capture);
		var (ownerId, participantId, adminId) = await AccountsAsync(host);
		var intruderId = await AddOrganizerAsync(host, "intruder@example.test");
		var eventId = await EventAsync(database, ownerId, EventStatus.Published);
		await using (var db = database.CreateContext())
		{
			db.Registrations.Add(new Registration { UserId = participantId, EventId = eventId, CreatedAt = new DateTime(2026, 4, 2) });
			await db.SaveChangesAsync();
		}

		using var admin = Browser(host);
		await SignInAsync(admin, AdminEmail);
		var grant = await PostAsync(admin, $"/AdminUsers/GrantOrganizer/{participantId}", "/AdminUsers");
		Assert.Equal(HttpStatusCode.Redirect, grant.StatusCode);
		var remove = await PostAsync(admin, $"/AdminUsers/RemoveOrganizer/{participantId}", "/AdminUsers");
		Assert.Equal(HttpStatusCode.Redirect, remove.StatusCode);
		var cancel = await PostAsync(admin, $"/Admin/CancelEvent/{eventId}", "/Admin/Events");
		Assert.Equal(HttpStatusCode.Redirect, cancel.StatusCode);

		// an ordinary organizer asking for a roster that is not theirs
		using var intruder = Browser(host);
		await SignInAsync(intruder, "intruder@example.test");
		var foreign = await intruder.GetAsync($"/Events/Registrations/{eventId}");
		Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
		Assert.DoesNotContain(ParticipantEmail, await foreign.Content.ReadAsStringAsync());

		var security = capture.Entries.Where(entry => entry.Contains("Security action")).ToList();
		Assert.Contains(security, entry => entry.Contains("OrganizerGrant") && entry.Contains(adminId) &&
			entry.Contains(participantId) && entry.Contains("Succeeded") && entry.Contains("trace"));
		Assert.Contains(security, entry => entry.Contains("OrganizerRemove") && entry.Contains(adminId));
		Assert.Contains(security, entry => entry.Contains("AdminEventCancel") && entry.Contains($"Event/{eventId}"));

		var everything = string.Join("\n", capture.Entries);
		Assert.DoesNotContain(ParticipantEmail, everything);
		Assert.DoesNotContain(OwnerEmail, everything);
		Assert.DoesNotContain(AdminEmail, everything);
		Assert.DoesNotContain("intruder@example.test", everything);
		Assert.DoesNotContain(Password, everything);
	}

	private static async Task<string> AddOrganizerAsync(WebApplicationFactory<Program> host, string email)
	{
		using var scope = host.Services.CreateScope();
		var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
		var user = new ApplicationUser { UserName = email, Email = email, DisplayName = email };
		Assert.True((await users.CreateAsync(user, Password)).Succeeded);
		Assert.True((await users.AddToRoleAsync(user, RoleNames.Organizer)).Succeeded);
		return user.Id;
	}

	// ---------- writers that wait on the same event row ----------

	// holds the same row lock the application uses, so a request has to wait behind it
	private sealed class EventRowHolder : IAsyncDisposable
	{
		private readonly SqlConnection _connection;
		private SqlTransaction? _transaction;
		public int SessionId { get; private set; }

		private EventRowHolder(SqlConnection connection) => _connection = connection;

		public static async Task<EventRowHolder> LockAsync(IsolatedSqlServerDatabase database, int eventId)
		{
			var connection = new SqlConnection(database.ConnectionString);
			await connection.OpenAsync();
			var holder = new EventRowHolder(connection);
			holder._transaction = (SqlTransaction)await connection.BeginTransactionAsync();
			await using (var lockCommand = new SqlCommand(
				"SELECT [Id] FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = @id", connection, holder._transaction))
			{
				lockCommand.Parameters.AddWithValue("@id", eventId);
				await lockCommand.ExecuteScalarAsync();
			}
			await using var spid = new SqlCommand("SELECT @@SPID", connection, holder._transaction);
			holder.SessionId = Convert.ToInt32(await spid.ExecuteScalarAsync());
			return holder;
		}

		public async Task ExecuteAsync(string sql, int eventId, object value)
		{
			await using var command = new SqlCommand(sql, _connection, _transaction);
			command.Parameters.AddWithValue("@id", eventId);
			command.Parameters.AddWithValue("@value", value);
			await command.ExecuteNonQueryAsync();
		}

		public async Task CommitAsync()
		{
			if (_transaction is not null)
			{
				await _transaction.CommitAsync();
				_transaction = null;
			}
		}

		public async ValueTask DisposeAsync()
		{
			if (_transaction is not null)
			{
				await _transaction.RollbackAsync(); // never leave a lock behind
			}
			await _connection.DisposeAsync();
		}
	}

	// waits until SQL Server reports a request blocked behind the holder, no guessing with a sleep
	private static async Task AssertBlockedAsync(IsolatedSqlServerDatabase database, int holderSession)
	{
		await using var connection = new SqlConnection(database.ConnectionString);
		await connection.OpenAsync();
		for (var attempt = 0; attempt < 100; attempt++)
		{
			await using var command = new SqlCommand(
				"SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @spid", connection);
			command.Parameters.AddWithValue("@spid", holderSession);
			if (Convert.ToInt32(await command.ExecuteScalarAsync()) > 0) return;
			await Task.Delay(100);
		}
		Assert.Fail("INCONCLUSIVE: no request was seen waiting on the event row lock.");
	}

	[Theory]
	[InlineData("publish")]
	[InlineData("organizer-cancel")]
	[InlineData("admin-cancel")]
	[InlineData("registration-cancel")]
	[InlineData("register")]
	public async Task LockedEventRow_SecondWriterSeesTheFirstWritersCommittedState(string kind)
	{
		await using var database = await IsolatedSqlServerDatabase.CreateAsync();
		using var host = CreateHost(database);
		var (ownerId, participantId, _) = await AccountsAsync(host);
		var status = kind == "publish" ? EventStatus.Draft : EventStatus.Published;
		var eventId = await EventAsync(database, ownerId, status);
		var registrationId = 0;
		if (kind == "registration-cancel")
		{
			await using var db = database.CreateContext();
			var registration = new Registration { UserId = participantId, EventId = eventId, CreatedAt = new DateTime(2026, 4, 2) };
			db.Registrations.Add(registration);
			await db.SaveChangesAsync();
			registrationId = registration.Id;
		}

		// tokens first, before the lock is held
		using var browser = Browser(host);
		var email = kind switch { "admin-cancel" => AdminEmail, "publish" or "organizer-cancel" => OwnerEmail, _ => ParticipantEmail };
		await SignInAsync(browser, email);
		var tokenPath = kind == "admin-cancel" ? "/Admin/Events" : kind == "publish" || kind == "organizer-cancel"
			? "/Events/Manage" : "/Registrations/Mine";
		var token = await TokenAsync(browser, tokenPath);
		var path = kind switch
		{
			"publish" => $"/Events/Publish/{eventId}",
			"organizer-cancel" => $"/Events/Cancel/{eventId}",
			"admin-cancel" => $"/Admin/CancelEvent/{eventId}",
			"registration-cancel" => $"/Registrations/Cancel/{registrationId}",
			_ => $"/Registrations/Register/{eventId}"
		};

		using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
		await using var holder = await EventRowHolder.LockAsync(database, eventId);
		var pending = browser.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>
		{
			["__RequestVerificationToken"] = token
		}), timeout.Token);

		await AssertBlockedAsync(database, holder.SessionId);
		Assert.False(pending.IsCompleted);

		// the first writer changes the event, then commits
		if (kind == "register")
		{
			await holder.ExecuteAsync("UPDATE [Events] SET [Status] = @value WHERE [Id] = @id", eventId, (int)EventStatus.Cancelled);
		}
		else
		{
			await holder.ExecuteAsync("UPDATE [Events] SET [StartDateTime] = @value, [EndDateTime] = DATEADD(hour, 2, @value) WHERE [Id] = @id",
				eventId, new DateTime(2026, 4, 1, 10, 0, 0));
		}
		await holder.CommitAsync();

		var response = await pending;
		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

		await using var verify = database.CreateContext();
		var saved = await verify.Events.AsNoTracking().SingleAsync(item => item.Id == eventId);
		Assert.Equal(ownerId, saved.OrganizerId);
		switch (kind)
		{
			case "publish":
				Assert.Equal(EventStatus.Draft, saved.Status);
				break;
			case "organizer-cancel":
			case "admin-cancel":
				Assert.Equal(EventStatus.Published, saved.Status);
				break;
			case "registration-cancel":
				Assert.True(await verify.Registrations.AnyAsync(item => item.Id == registrationId));
				break;
			case "register":
				Assert.Equal(EventStatus.Cancelled, saved.Status);
				Assert.False(await verify.Registrations.AnyAsync(item => item.EventId == eventId));
				break;
		}
	}
}
