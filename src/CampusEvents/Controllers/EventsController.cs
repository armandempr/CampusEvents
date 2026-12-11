using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace CampusEvents.Controllers;

public class EventsController : Controller
{
	private readonly ILogger<EventsController> _logger;
	private readonly ApplicationDbContext _context;
	private readonly TimeProvider _timeProvider;
	private readonly UserManager<ApplicationUser> _userManager;
	private const int DefaultPageSize = 10;

	// only these sizes are accepted
	private static readonly int[] AllowedPageSizes =
	{
		10, 25, 50
	};

	public EventsController(
		ILogger<EventsController> logger,
		ApplicationDbContext context,
		TimeProvider timeProvider,
		UserManager<ApplicationUser> userManager)
	{
		_logger = logger;
		_context = context;
		_timeProvider = timeProvider;
		_userManager = userManager;
	}

	// the public catalog has no [Authorize], anonymous visitors need it
	public async Task<IActionResult> Index(string? search, int? categoryId, int? page, int? pageSize)
	{
		_logger.LogInformation("Loading Published upcoming CEMS events with public filters and paging.");

		// pageSize is strict, if it is in the url it has to be valid
		var pageSizeWasSupplied = Request.Query.ContainsKey(nameof(pageSize));

		if (pageSizeWasSupplied && (!pageSize.HasValue || !AllowedPageSizes.Contains(pageSize.Value)))
		{
			var errorViewModel = new ErrorPageViewModel
			{
				Title = "Invalid Page Size", Message = "Choose a page size of 10, 25, or 50.",
				ReturnUrl = Url.Action("Index", "Events"), ReturnLabel = "Return to Events"
			};

			Response.StatusCode = StatusCodes.Status400BadRequest;

			return View("BadRequest", errorViewModel);
		}

		var currentPageSize = pageSize.GetValueOrDefault(DefaultPageSize);
		var now = _timeProvider.GetLocalNow().DateTime;

		// the published and future rule always comes first, filters only narrow it
		IQueryable<Event> query = _context.Events
			.AsNoTracking()
			.Include(eventItem => eventItem.Category)
			.Where(eventItem => eventItem.Status == EventStatus.Published && eventItem.StartDateTime > now);

		if (!string.IsNullOrWhiteSpace(search))
		{
			var searchTerm = search.Trim(); // Match normalized text; retain the original value for the form.

			query = query.Where(eventItem => eventItem.Title.Contains(searchTerm) || eventItem.Location.Contains(searchTerm));
		}

		if (categoryId.HasValue)
		{
			query = query.Where(eventItem => eventItem.CategoryId == categoryId.Value);
		}

		// count before Skip and Take so it covers every match
		var totalCount = await query.CountAsync();
		var totalPages = (int)Math.Ceiling(totalCount / (double)currentPageSize);

		// page is forgiving, bad values just land on a valid page
		var currentPage = page.GetValueOrDefault(1);

		if (currentPage < 1)
		{
			currentPage = 1;
		}

		if (totalPages > 0 && currentPage > totalPages)
		{
			currentPage = totalPages;
		}

		if (totalPages == 0)
		{
			currentPage = 1;
		}

		// EF Core Skip accepts an Int32 offset; calculate in a wider type before converting.
		var offset = ((long)currentPage - 1) * currentPageSize;

		if (offset > int.MaxValue)
		{
			Response.StatusCode = StatusCodes.Status400BadRequest;
			return View("BadRequest", new ErrorPageViewModel
			{
				Title = "Page Range Unavailable",
				Message = "Choose an earlier page in the event catalog.", ReturnUrl = Url.Action("Index", "Events"),
				ReturnLabel = "Return to Events"
			});
		}

		var events = await query
			.OrderBy(eventItem => eventItem.StartDateTime)
			.ThenBy(eventItem => eventItem.Id)
			.Skip((int)offset)
			.Take(currentPageSize)
			.ToListAsync();

		// separate query, the dropdown needs every category and not just the ones on this page
		var categories = await _context.Categories
			.AsNoTracking()
			.OrderBy(category => category.Name)
			.ToListAsync();

		var viewModel = new EventSearchViewModel
		{
			Events = events, Categories = categories, Search = search, CategoryId = categoryId,
			CurrentPage = currentPage, PageSize = currentPageSize, PageSizeOptions = AllowedPageSizes, TotalCount = totalCount,
			TotalPages = totalPages
		};

		return View(viewModel);
	}

	public async Task<IActionResult> Details(int id)
	{
		var eventItem = await _context.Events
			.AsNoTracking()
			.Include(item => item.Category)
			.Include(item => item.Organizer)
			.SingleOrDefaultAsync(item => item.Id == id && item.Status == EventStatus.Published);

		if (eventItem is null)
		{
			return EventNotFound();
		}

		return View(eventItem);
	}

	// only the organizer role, and only their own events come back
	[HttpGet]
	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Manage()
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		var events = await _context.Events
			.AsNoTracking()
			.Include(eventItem => eventItem.Category)
			.Where(eventItem => eventItem.OrganizerId == organizer.Id)
			.OrderBy(eventItem => eventItem.StartDateTime)
			.ThenBy(eventItem => eventItem.Id)
			.ToListAsync();

		return View(events);
	}

	// fills the category dropdown, create and edit both need it
	private async Task PopulateCategoryOptionsAsync(EventInputModel model)
	{
		var categories = await _context.Categories
			.AsNoTracking()
			.OrderBy(category => category.Name)
			.ToListAsync();

		model.CategoryOptions = categories
			.Select(category => new SelectListItem(category.Name, category.Id.ToString()))
			.ToList();
	}

	// the dropdown can be edited in the browser so the id is checked against the database
	private async Task ValidateCategoryAsync(EventInputModel model)
	{
		if (!model.CategoryId.HasValue || model.CategoryId.Value <= 0)
		{
			return;
		}

		var categoryExists = await _context.Categories
			.AnyAsync(category => category.Id == model.CategoryId.Value);

		if (!categoryExists)
		{
			ModelState.AddModelError(nameof(model.CategoryId), "Select an existing Category.");
		}
	}

	[HttpGet]
	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Create()
	{
		var model = new EventInputModel();

		await PopulateCategoryOptionsAsync(model);

		return View(model);
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(EventInputModel model)
	{
		await ValidateCategoryAsync(model);

		// nothing is saved unless every check passes
		if (!ModelState.IsValid)
		{
			await PopulateCategoryOptionsAsync(model);
			return View(model);
		}

		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		// One captured local wall-clock value for this successful Create operation.
		var now = _timeProvider.GetLocalNow().DateTime;

		var eventItem = new Event
		{
			Title = model.Title.Trim(),
			Description = model.Description.Trim(),
			CategoryId = model.CategoryId!.Value,
			Location = model.Location.Trim(),
			StartDateTime = model.StartDateTime!.Value,
			EndDateTime = model.EndDateTime!.Value,
			Capacity = model.Capacity!.Value,

			// the server sets these, the browser never gets a say
			OrganizerId = organizer.Id,
			Status = EventStatus.Draft,
			CreatedAt = now
		};

		_context.Events.Add(eventItem);
		await _context.SaveChangesAsync();

		// redirect after post so a refresh does not submit twice
		return RedirectToAction(nameof(Manage));
	}

	[HttpGet]
	[Authorize(Roles = RoleNames.Organizer)]
	public async Task<IActionResult> Edit(int id)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		// id, owner and draft status all have to match or it looks like it does not exist
		var eventItem = await _context.Events.AsNoTracking().FirstOrDefaultAsync(eventItem =>
			eventItem.Id == id && eventItem.OrganizerId == organizer.Id && eventItem.Status == EventStatus.Draft);

		if (eventItem is null)
		{
			return EventNotFound();
		}

		var model = new EventInputModel
		{
			Title = eventItem.Title,
			Description = eventItem.Description,
			CategoryId = eventItem.CategoryId,
			Location = eventItem.Location,
			StartDateTime = eventItem.StartDateTime,
			EndDateTime = eventItem.EndDateTime,
			Capacity = eventItem.Capacity
		};

		await PopulateCategoryOptionsAsync(model);

		return View(model);
	}

	[HttpPost]
	[Authorize(Roles = RoleNames.Organizer)]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, EventInputModel model)
	{
		var organizer = await _userManager.GetUserAsync(User);

		if (organizer is null)
		{
			return Challenge();
		}

		// look the event up again on the post, the form can not be trusted
		var eventItem = await _context.Events.FirstOrDefaultAsync(eventItem =>
			eventItem.Id == id && eventItem.OrganizerId == organizer.Id && eventItem.Status == EventStatus.Draft);

		if (eventItem is null)
		{
			return EventNotFound();
		}

		await ValidateCategoryAsync(model);

		if (!ModelState.IsValid)
		{
			await PopulateCategoryOptionsAsync(model);
			return View(model);
		}

		// only the approved fields get copied, owner status and created time stay as they are
		eventItem.Title = model.Title.Trim();
		eventItem.Description = model.Description.Trim();
		eventItem.CategoryId = model.CategoryId!.Value;
		eventItem.Location = model.Location.Trim();
		eventItem.StartDateTime = model.StartDateTime!.Value;
		eventItem.EndDateTime = model.EndDateTime!.Value;
		eventItem.Capacity = model.Capacity!.Value;

		await _context.SaveChangesAsync();

		return RedirectToAction(nameof(Manage));
	}

	private ViewResult EventNotFound()
	{
		Response.StatusCode = StatusCodes.Status404NotFound;
		return View("EventNotFound");
	}
}
