using CampusEvents.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CampusEvents.Tests;

public class EventsControllerTests
{
	[Fact]
	public void Index_ReturnsViewWithExpectedTemporaryTitle()
	{
		// arrange, a do-nothing logger so no web server is needed
		var controller = new EventsController(NullLogger<EventsController>.Instance);

		// act, call the action directly
		var result = controller.Index();

		// assert, check the result type and the exact title
		var view = Assert.IsType<ViewResult>(result);
		var title = Assert.IsType<string>(view.Model);
		Assert.Equal("Student Research Showcase", title);
	}
}
