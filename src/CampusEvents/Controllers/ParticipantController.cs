using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Controllers;

public class ParticipantController : Controller
{
	// any signed in user can open this, no role needed
	[Authorize]
	public IActionResult Index()
	{
		return View();
	}
}
