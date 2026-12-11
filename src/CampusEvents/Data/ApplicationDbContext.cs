using CampusEvents.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

// now inherits from IdentityDbContext so the identity tables come along
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
	public const string CategoryNameCollation = "SQL_Latin1_General_CP1_CI_AS";

	public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
	{
	}

	public DbSet<Category> Categories => Set<Category>();

	public DbSet<Event> Events => Set<Event>();

	public DbSet<Registration> Registrations => Set<Registration>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		// has to run first, it configures the identity model
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<ApplicationUser>(entity =>
		{
			entity.Property(user => user.DisplayName).IsRequired();
		});

		modelBuilder.Entity<Category>(entity =>
		{
			// case insensitive collation plus a unique index, so Music and music cannot coexist
			entity.Property(category => category.Name).IsRequired().HasMaxLength(100).UseCollation(CategoryNameCollation);

			entity.HasIndex(category => category.Name).IsUnique();
		});

		modelBuilder.Entity<Event>(entity =>
		{
			entity.Property(eventItem => eventItem.Title).IsRequired();
			entity.Property(eventItem => eventItem.Description).IsRequired();
			entity.Property(eventItem => eventItem.Location).IsRequired();

			entity.HasOne(eventItem => eventItem.Category)
				.WithMany(category => category.Events)
				.HasForeignKey(eventItem => eventItem.CategoryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(eventItem => eventItem.Organizer)
				.WithMany(user => user.OrganizedEvents)
				.HasForeignKey(eventItem => eventItem.OrganizerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.ToTable("Events", table =>
			{
				table.HasCheckConstraint("CK_Events_StartBeforeEnd", "[StartDateTime] < [EndDateTime]");

				table.HasCheckConstraint("CK_Events_CapacityPositive", "[Capacity] > 0");
			});
		});

		modelBuilder.Entity<Registration>(entity =>
		{
			entity.HasOne(registration => registration.User).WithMany(user => user.Registrations)
				.HasForeignKey(registration => registration.UserId).OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(registration => registration.Event).WithMany(eventItem => eventItem.Registrations)
				.HasForeignKey(registration => registration.EventId).OnDelete(DeleteBehavior.Restrict);

			// speeds up counting registrations for one event
			entity.HasIndex(registration => registration.EventId);

			// the database itself refuses a second row for the same user and event
			entity.HasIndex(registration => new { registration.UserId, registration.EventId }).IsUnique();
		});
	}
}
