using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace CampusEvents.Controllers;

public class EventsController : Controller
{
	private readonly ILogger<EventsController> _logger;

	// the framework hands us the logger through dependency injection
	public EventsController(ILogger<EventsController> logger)
	{
		_logger = logger;
	}

	public IActionResult Index()
	{
		_logger.LogInformation("Handling request for the CEMS Events page.");

		var featuredEventTitle = "Student Research Showcase";

		// the string goes to the view as its model
		return View(model: featuredEventTitle);
	}
}
