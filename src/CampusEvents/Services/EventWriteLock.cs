using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

// one place that locks an event row, every writer that touches an event uses it
public static class EventWriteLock
{
	public static Task<Event?> LoadAsync(ApplicationDbContext context, int eventId)
	{
		return context.Events.FromSqlInterpolated($@"
			SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK)
			WHERE [Id] = {eventId}").SingleOrDefaultAsync();
	}
}
