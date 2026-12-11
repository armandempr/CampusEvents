using CampusEvents.Models;

namespace CampusEvents.ViewModels;

// the event plus numbers worked out for this one page view
public class EventDetailsViewModel
{
	public Event EventItem { get; set; } = null!;

	public int CurrentRegistrationCount { get; set; }

	public int RemainingCapacity { get; set; }

	public bool IsCurrentUserRegistered { get; set; }
}
