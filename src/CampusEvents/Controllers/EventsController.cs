using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CampusEvents.Controllers;

public class EventsController : Controller
{
	private readonly ILogger<EventsController> _logger;
	private readonly ApplicationDbContext _context;
	private readonly TimeProvider _timeProvider;

	// all three come from dependency injection
	public EventsController(ILogger<EventsController> logger, ApplicationDbContext context, TimeProvider timeProvider)
	{
		_logger = logger;
		_context = context;
		_timeProvider = timeProvider;
	}

	public async Task<IActionResult> Index()
	{
		_logger.LogInformation("Loading Published upcoming CEMS events.");

		// one clock reading per request so every check uses the same cutoff
		var now = _timeProvider.GetLocalNow().DateTime;

		// the filter and order are part of the sql, nothing is loaded until ToListAsync
		var query = _context.Events.AsNoTracking()
			.Include(eventItem => eventItem.Category)
			.Where(eventItem => eventItem.Status == EventStatus.Published && eventItem.StartDateTime > now)
			.OrderBy(eventItem => eventItem.StartDateTime).ThenBy(eventItem => eventItem.Id);

		var events = await query.ToListAsync();
		return View(events);
	}

	public async Task<IActionResult> Details(int id)
	{
		// id and published status are checked together so a draft id looks like a missing one
		var query = _context.Events.AsNoTracking()
			.Include(item => item.Category).Include(item => item.Organizer)
			.Where(item => item.Id == id && item.Status == EventStatus.Published);

		var eventItem = await query.SingleOrDefaultAsync();

		if (eventItem is null)
		{
			return EventNotFound();
		}

		return View(eventItem);
	}

	// friendly page but the status code stays 404
	private ViewResult EventNotFound()
	{
		Response.StatusCode = StatusCodes.Status404NotFound;
		return View("EventNotFound");
	}
}
