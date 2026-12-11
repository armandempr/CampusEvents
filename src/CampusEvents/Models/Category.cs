namespace CampusEvents.Models;

public class Category
{
	public int Id { get; set; }

	public string Name { get; set; } = string.Empty;

	// one category has many events
	public ICollection<Event> Events { get; set; } = new List<Event>();
}
