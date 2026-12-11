using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<RegistrationService>();

// connection string comes from user secrets, not from a tracked file
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
	?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

// identity handles passwords, users and roles for us
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
	options.User.RequireUniqueEmail = true;
	options.Password.RequiredLength = 8;
	options.Password.RequireDigit = true;
	options.Password.RequireLowercase = true;
	options.Password.RequireUppercase = true;
	options.Password.RequireNonAlphanumeric = false;
	options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
	options.LoginPath = "/Account/Login";
	options.AccessDeniedPath = "/Account/AccessDenied";
});

// lab values, a real budget would come from traffic numbers and the abuse policy
// tests can shrink or widen them through configuration, the defaults are 5 per minute
var accountPostPermits = builder.Configuration.GetValue<int?>("RateLimiting:AccountPost:PermitLimit") ?? 5;
var accountPostWindow = TimeSpan.FromSeconds(builder.Configuration.GetValue<int?>("RateLimiting:AccountPost:WindowSeconds") ?? 60);

builder.Services.AddRateLimiter(options =>
{
	options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

	// one budget per path and per client address, login and register do not share it
	options.AddPolicy("account-post", context =>
		RateLimitPartition.GetFixedWindowLimiter(
			partitionKey: $"{context.Request.Path.Value?.ToLowerInvariant()}:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
			factory: _ => new FixedWindowRateLimiterOptions
			{
				PermitLimit = accountPostPermits,
				Window = accountPostWindow,
				QueueLimit = 0,
				AutoReplenishment = true
			}));

	options.OnRejected = async (context, cancellationToken) =>
	{
		context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
		if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
		{
			context.HttpContext.Response.Headers["Retry-After"] =
				Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
		}
		await context.HttpContext.Response.WriteAsync(
			"Too many attempts. Please try again later.", cancellationToken);
	};
});

// only these four fields are logged, no headers, cookies, query string or bodies
builder.Services.AddHttpLogging(options =>
{
	options.LoggingFields =
		HttpLoggingFields.RequestMethod |
		HttpLoggingFields.RequestPath |
		HttpLoggingFields.ResponseStatusCode |
		HttpLoggingFields.Duration;
	options.CombineLogs = true;
});

var app = builder.Build();

// first, so it can see the final status of handled errors and rate limit refusals
app.UseHttpLogging();

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
// after routing so the endpoint policy is known, before authentication
app.UseRateLimiter();
// order matters, who are you first and then what can you do
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

if (app.Environment.IsDevelopment())
{
	using var scope = app.Services.CreateScope();
	var services = scope.ServiceProvider;
	var context = services.GetRequiredService<ApplicationDbContext>();
	await DbInitializer.SeedAsync(context, services.GetRequiredService<TimeProvider>());
	await IdentitySeedData.SeedAsync(services, builder.Configuration);
}

app.Run();

// Allows the existing integration-test project to host the real application.
public partial class Program { }
