using System.Security.Cryptography;
using EventHub.Common.Constants;
using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Data.Seeding;
using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;
using EventHub.Web.ViewModels.Event;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class DemoDataSeederTests : SqlServerTest
{
    private DemoDataSeeder Seeder => FromServices(Services);

    [Fact]
    public async Task Seed_builds_the_complete_dataset_and_respects_reservation_and_review_rules()
    {
        var password = NewPassword();

        Assert.True(await Seeder.SeedAsync(() => password, Cancellation));

        Assert.Equal(10, await Db.Categories.CountAsync(Cancellation));
        Assert.Equal(12, await Db.Venues.CountAsync(Cancellation));
        Assert.Equal(7, await Db.Venues.Select(venue => venue.City).Distinct().CountAsync(Cancellation));

        var profiles = await Db.Users.AsNoTracking().Where(user => user.Email!.EndsWith("@eventhub.example"))
            .ToListAsync(Cancellation);
        Assert.Equal(16, profiles.Count);
        foreach (var profile in profiles)
        {
            var roles = await Users.GetRolesAsync(profile);
            Assert.Contains(RoleConstants.User, roles);
            Assert.DoesNotContain(RoleConstants.Administrator, roles);
            Assert.Equal(profile.Email!.StartsWith("demo.organizer", StringComparison.Ordinal),
                roles.Contains(RoleConstants.Organizer));
        }
        Assert.Equal(4, profiles.Count(profile => profile.Email!.StartsWith("demo.organizer", StringComparison.Ordinal)));
        Assert.True(await Users.CheckPasswordAsync(profiles[0], password));

        var events = await Db.Events.AsNoTracking().ToDictionaryAsync(entity => entity.Id, Cancellation);
        Assert.Equal(30, events.Count);
        Assert.Equal(18, events.Values.Count(entity => entity.IsApproved && !entity.IsCancelled && entity.StartDate > Now));
        Assert.Equal(4, events.Values.Count(entity => !entity.IsApproved && !entity.IsCancelled && entity.StartDate > Now));
        Assert.Equal(6, events.Values.Count(entity => entity.IsApproved && !entity.IsCancelled && entity.EndDate < Now));
        Assert.Equal(2, events.Values.Count(entity => entity.IsCancelled));
        Assert.All(events.Values, entity =>
        {
            Assert.True(entity.CreatedOn < entity.StartDate && entity.StartDate < entity.EndDate);
            Assert.True(DemoEventImages.IsLocalPath(entity.ImageUrl!));
        });

        var bookings = await Db.Reservations.AsNoTracking().ToListAsync(Cancellation);
        Assert.Equal(100, bookings.Count);
        var activeBookings = bookings.Where(booking => !booking.IsCancelled).ToLookup(booking => booking.EventId);
        Assert.All(events.Values, entity => Assert.InRange(activeBookings[entity.Id].Count(), 0, entity.Capacity));
        Assert.All(bookings, booking =>
        {
            var entity = events[booking.EventId];
            Assert.NotEqual(entity.OrganizerId, booking.UserId);
            Assert.True(entity.IsApproved && booking.ReservedOn < entity.StartDate);
            if (booking.IsCancelled)
            {
                Assert.InRange(booking.CancelledOn!.Value, booking.ReservedOn, entity.StartDate);
            }
            else
            {
                Assert.False(entity.IsCancelled);
                Assert.Null(booking.CancelledOn);
            }
        });
        Assert.Equal(98, bookings.Count(booking => !booking.IsCancelled));
        Assert.Equal(100, bookings.Select(booking => (booking.EventId, booking.UserId)).Distinct().Count());

        var reviews = await Db.Reviews.AsNoTracking().ToListAsync(Cancellation);
        Assert.Equal(25, reviews.Count);
        Assert.Equal(25, reviews.Select(review => (review.EventId, review.UserId)).Distinct().Count());
        Assert.All(reviews, review =>
        {
            var entity = events[review.EventId];
            Assert.True(entity.IsApproved && !entity.IsCancelled && entity.EndDate < review.CreatedOn && review.CreatedOn < Now);
            Assert.Contains(activeBookings[entity.Id], booking => booking.UserId == review.UserId);
            Assert.InRange(review.Rating, 1, 5);
            Assert.InRange(review.Comment.Length, 10, 1000);
        });

        var favorites = await Db.FavoriteEvents.AsNoTracking().ToListAsync(Cancellation);
        Assert.Equal(40, favorites.Count);
        Assert.Equal(40, favorites.Select(favorite => (favorite.EventId, favorite.UserId)).Distinct().Count());
        Assert.All(favorites, favorite =>
        {
            var entity = events[favorite.EventId];
            Assert.True(entity.IsApproved && !entity.IsCancelled && favorite.AddedOn < entity.StartDate);
        });
    }

    [Fact]
    public async Task Seed_supports_catalog_queries_remaining_seats_reviews_and_admin_statistics()
    {
        await Seeder.SeedAsync(NewPassword, Cancellation);
        var catalog = new EventService(Db);
        var reservations = new ReservationService(Db);
        var admin = new AdminService(Db, Users);

        var first = await catalog.GetAllAsync(new() { CurrentPage = 1 });
        var second = await catalog.GetAllAsync(new() { CurrentPage = 2 });
        Assert.Equal(18, first.TotalEvents);
        Assert.Equal(2, first.TotalPages);
        Assert.Equal(9, first.Events.Count());
        Assert.Equal(9, second.Events.Count());
        Assert.Empty(first.Events.Select(entity => entity.Id).Intersect(second.Events.Select(entity => entity.Id)));
        var search = await catalog.GetAllAsync(new() { SearchTerm = "бадминтон" });
        Assert.Single(search.Events);
        var filtered = await catalog.GetAllAsync(new() { CategoryId = 4, City = "София" });
        Assert.Equal("Практическа лаборатория по достъпност", Assert.Single(filtered.Events).Title);
        var popular = await catalog.GetAllAsync(new() { Sorting = EventSorting.MostPopular });
        var soldOut = popular.Events.First();
        var lastSeat = popular.Events.Skip(1).First();
        Assert.Equal("Практическа лаборатория по достъпност", soldOut.Title);
        Assert.Equal(0, await reservations.GetAvailableSeatsAsync(soldOut.Id));
        Assert.Equal(1, await reservations.GetAvailableSeatsAsync(lastSeat.Id));
        var byRating = await catalog.GetAllAsync(new() { Sorting = EventSorting.HighestRated });
        Assert.All(byRating.Events, item => Assert.Equal(0d, item.AverageRating));

        var completed = await Db.Events.AsNoTracking().SingleAsync(entity => entity.Title == "Форум „Първа работа в ИТ“", Cancellation);
        var details = Assert.IsType<EventDetailsViewModel>(await catalog.GetDetailsAsync(completed.Id));
        Assert.Equal(5, details.ReviewCount);
        Assert.Equal(4.2, details.AverageRating, precision: 1);
        Assert.Equal(5, (await new ReviewService(Db).GetEventReviewsAsync(completed.Id)).Count());
        var dashboard = await admin.GetDashboardAsync();
        Assert.Equal(20, dashboard.TotalUsers); // Four independent fixture users plus the demo profiles.
        Assert.Equal(18, dashboard.UpcomingEvents);
        Assert.Equal(100, dashboard.TotalReservations);
        Assert.Equal(25, dashboard.TotalReviews);
        Assert.Equal(40, dashboard.TotalFavorites);
        Assert.Equal(4, (await admin.GetPendingEventsAsync()).Count());
    }

    [Fact]
    public async Task Rerun_does_not_read_the_password_overwrite_changes_or_restore_removed_records()
    {
        Assert.True(await Seeder.SeedAsync(NewPassword, Cancellation));
        var profile = await Db.Users.SingleAsync(user => user.Email == "demo.user01@eventhub.example", Cancellation);
        profile.FirstName = "Редактирано";
        var cancelled = await Db.Reservations.FirstAsync(booking => !booking.IsCancelled, Cancellation);
        cancelled.IsCancelled = true;
        cancelled.CancelledOn = Now;
        var pending = await Db.Events.FirstAsync(entity => !entity.IsApproved, Cancellation);
        var favorite = await Db.FavoriteEvents.FirstAsync(Cancellation);
        var review = await Db.Reviews.FirstAsync(Cancellation);
        Db.RemoveRange(pending, favorite, review);
        await SaveAsync();

        Assert.False(await Seeder.SeedAsync(() => throw new InvalidOperationException("Password should not be read"), Cancellation));

        Assert.Equal(29, await Db.Events.CountAsync(Cancellation));
        Assert.Equal(39, await Db.FavoriteEvents.CountAsync(Cancellation));
        Assert.Equal(24, await Db.Reviews.CountAsync(Cancellation));
        Assert.Equal(20, await Db.Users.CountAsync(Cancellation));
        Assert.Equal(1, await Db.DemoSeedRuns.CountAsync(Cancellation));
        Assert.Equal("Редактирано", await Db.Users.Where(user => user.Id == profile.Id)
            .Select(user => user.FirstName).SingleAsync(Cancellation));
        Assert.True(await Db.Reservations.AnyAsync(row => row.Id == cancelled.Id && row.IsCancelled, Cancellation));
    }

    [Fact]
    public async Task An_existing_address_rolls_back_the_seed_and_preserves_the_account_and_role()
    {
        var existing = NewUser("existing");
        existing.Email = "demo.user05@eventhub.example";
        existing.NormalizedEmail = existing.Email.ToUpperInvariant();
        Db.Users.Add(existing);
        Db.UserRoles.Add(new IdentityUserRole<string> { UserId = existing.Id, RoleId = RoleConstants.Administrator });
        await SaveAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Seeder.SeedAsync(NewPassword, Cancellation));

        Assert.Equal(5, await Db.Users.CountAsync(Cancellation));
        Assert.False(await Db.Events.AnyAsync(Cancellation));
        Assert.False(await Db.DemoSeedRuns.AnyAsync(Cancellation));
        var unchanged = await Db.Users.AsNoTracking().SingleAsync(user => user.Id == existing.Id, Cancellation);
        Assert.Equal("Test", unchanged.FirstName);
        Assert.Equal(RoleConstants.Administrator, Assert.Single(await Users.GetRolesAsync(unchanged)));
    }

    [Fact]
    public async Task Concurrent_instances_commit_the_dataset_once()
    {
        var password = NewPassword();
        await using var otherScope = Services.CreateAsyncScope();
        var otherSeeder = FromServices(otherScope.ServiceProvider);

        var results = await Task.WhenAll(Seeder.SeedAsync(() => password, Cancellation),
            otherSeeder.SeedAsync(() => password, Cancellation));

        Assert.Single(results, applied => applied);
        Assert.Equal(1, await Db.DemoSeedRuns.CountAsync(Cancellation));
        Assert.Equal(30, await Db.Events.CountAsync(Cancellation));
        Assert.Equal(20, await Db.Users.CountAsync(Cancellation));
    }

    private static DemoDataSeeder FromServices(IServiceProvider services) =>
        new(services.GetRequiredService<ApplicationDbContext>(),
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            services.GetRequiredService<RoleManager<IdentityRole>>());

    private static string NewPassword() => $"aA8!{Convert.ToHexString(RandomNumberGenerator.GetBytes(18))}";
}
