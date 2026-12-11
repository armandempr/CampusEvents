namespace CampusEvents.Models;

public class ApplicationUser
{
	// string id, same shape identity uses by default
	public string Id { get; set; } = string.Empty;

	public string DisplayName { get; set; } = string.Empty;

	// the events this user organizes
	public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();
}
