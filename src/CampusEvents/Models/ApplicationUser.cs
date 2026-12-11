using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Models;

// IdentityUser already gives us Id, email, password hash and so on
public class ApplicationUser : IdentityUser
{
	public string DisplayName { get; set; } = string.Empty;

	public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();

	public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
