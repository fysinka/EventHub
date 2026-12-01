
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using EventHub.Data.Models;

namespace EventHub.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Event> Events { get; set; } = null!;

        public DbSet<Category> Categories { get; set; } = null!;

        public DbSet<Venue> Venues { get; set; } = null!;

        public DbSet<Reservation> Reservations { get; set; } = null!;

        public DbSet<Review> Reviews { get; set; } = null!;

        public DbSet<FavoriteEvent> FavoriteEvents { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // FavoriteEvent composite primary key
            builder.Entity<FavoriteEvent>()
                .HasKey(fe => new
                {
                    fe.UserId,
                    fe.EventId
                });

            // Event relationships
            builder.Entity<Event>()
                .HasOne(e => e.Category)
                .WithMany()
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Event>()
                .HasOne(e => e.Venue)
                .WithMany()
                .HasForeignKey(e => e.VenueId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Event>()
                .HasOne(e => e.Organizer)
                .WithMany()
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Reservation relationships
            builder.Entity<Reservation>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Reservation>()
                .HasOne(r => r.Event)
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate active reservations
            builder.Entity<Reservation>()
                .HasIndex(r => new
                {
                    r.UserId,
                    r.EventId
                })
                .IsUnique()
                .HasFilter("[IsCancelled] = 0");

            // Review relationships
            builder.Entity<Review>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Review>()
                .HasOne(r => r.Event)
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate reviews
            builder.Entity<Review>()
                .HasIndex(r => new
                {
                    r.UserId,
                    r.EventId
                })
                .IsUnique();

            // FavoriteEvent relationships
            builder.Entity<FavoriteEvent>()
                .HasOne(fe => fe.User)
                .WithMany()
                .HasForeignKey(fe => fe.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FavoriteEvent>()
                .HasOne(fe => fe.Event)
                .WithMany()
                .HasForeignKey(fe => fe.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique category names
            builder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique();

            // Event database constraints
            builder.Entity<Event>()
                .ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Event_Capacity",
                        "[Capacity] BETWEEN 1 AND 10000");

                    t.HasCheckConstraint(
                        "CK_Event_Dates",
                        "[EndDate] > [StartDate]");
                });

            // Review database constraints
            builder.Entity<Review>()
                .ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Review_Rating",
                        "[Rating] BETWEEN 1 AND 5");
                });

            // Reservation database constraints
            builder.Entity<Reservation>()
                .ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Reservation_Cancellation",
                        "([IsCancelled] = 0 AND [CancelledOn] IS NULL) OR " +
                        "([IsCancelled] = 1 AND [CancelledOn] IS NOT NULL)");
                });
        }
    }
}
