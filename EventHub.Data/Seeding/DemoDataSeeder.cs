using EventHub.Common.Constants;
using EventHub.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Data.Seeding;

public sealed class DemoDataSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles)
{
    private const string SeedId = "EventHub.DemoData.v1";

    public async Task<bool> SeedAsync(Func<string?> readPassword, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Keep the marker check and all inserts under the same database-scoped, transaction-owned lock.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {SeedId},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not acquire the EventHub demo seed lock.', 1;
            """, cancellationToken);

        if (await db.DemoSeedRuns.AnyAsync(run => run.Id == SeedId, cancellationToken))
        {
            return false;
        }

        string? password = readPassword();
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set DemoData:Password in the EventHub Web project User Secrets before enabling demo data.");
        }

        if (!await roles.RoleExistsAsync(RoleConstants.User) || !await roles.RoleExistsAsync(RoleConstants.Organizer))
        {
            throw new InvalidOperationException("Initialize the EventHub Identity roles before seeding demo data.");
        }

        var now = DateTime.UtcNow;
        var organizers = await CreateUsersAsync(DemoDataContent.Organizers, "organizer", password, now, cancellationToken);
        var attendees = await CreateUsersAsync(DemoDataContent.Attendees, "user", password, now, cancellationToken);
        var categories = await FindOrAddCategoriesAsync(cancellationToken);
        var venues = await FindOrAddVenuesAsync(cancellationToken);

        var upcoming = AddEvents(DemoDataContent.Upcoming, true, false);
        AddEvents(DemoDataContent.Pending, false, false);
        AddEvents(DemoDataContent.Completed, true, false);
        AddEvents(DemoDataContent.Cancelled, true, true);
        for (int user = 0; user < attendees.Count; user++)
        {
            int favorites = user < 4 ? 4 : 3;
            for (int index = 0; index < favorites; index++)
            {
                db.FavoriteEvents.Add(new FavoriteEvent
                {
                    User = attendees[user],
                    Event = upcoming[(user * 2 + index * 7) % upcoming.Count],
                    AddedOn = now.AddDays(-index)
                });
            }
        }

        db.DemoSeedRuns.Add(new DemoSeedRun { Id = SeedId, AppliedOnUtc = now });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;

        List<Event> AddEvents(DemoDataContent.Session[] sessions, bool approved, bool cancelled)
        {
            var events = new List<Event>();
            for (int index = 0; index < sessions.Length; index++)
            {
                var item = sessions[index];
                var start = now.Date.AddDays(item.Day).AddHours(item.HourUtc);
                var entity = new Event
                {
                    Title = item.Title,
                    Description = item.Description,
                    ImageUrl = DemoEventImages.ForCategory(item.Category),
                    StartDate = start,
                    EndDate = start.AddHours(item.DurationHours),
                    CreatedOn = now.AddDays(-45),
                    Capacity = item.Capacity,
                    Category = categories[item.Category - 1],
                    Venue = venues[item.Venue - 1],
                    Organizer = organizers[index % organizers.Count],
                    IsApproved = approved,
                    IsCancelled = cancelled
                };
                db.Events.Add(entity);
                events.Add(entity);

                for (int booking = 0; booking < item.Reservations; booking++)
                {
                    var attendee = attendees[(index * 2 + booking) % attendees.Count];
                    var reservedOn = item.Day < 0 ? start.AddDays(-7) : now.AddDays(-7);
                    db.Reservations.Add(new Reservation
                    {
                        Event = entity,
                        User = attendee,
                        ReservedOn = reservedOn,
                        IsCancelled = cancelled,
                        CancelledOn = cancelled ? now.AddDays(-2) : null
                    });
                    if (booking < item.Reviews)
                    {
                        db.Reviews.Add(new Review
                        {
                            Event = entity,
                            User = attendee,
                            Rating = 5 - (index + booking * 2) % 4,
                            Comment = DemoDataContent.ReviewComments[index][booking],
                            CreatedOn = entity.EndDate.AddHours(booking + 1)
                        });
                    }
                }
            }

            return events;
        }
    }

    private async Task<List<ApplicationUser>> CreateUsersAsync((string First, string Last)[] people,
        string accountType, string password, DateTime now, CancellationToken cancellationToken)
    {
        var profiles = new List<ApplicationUser>();
        for (int index = 0; index < people.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string email = $"demo.{accountType}{index + 1:00}@eventhub.example";
            if (await users.FindByEmailAsync(email) is not null || await users.FindByNameAsync(email) is not null)
            {
                throw new InvalidOperationException($"The demonstration address {email} is already in use.");
            }

            var (first, last) = people[index];
            var profile = new ApplicationUser
            {
                Email = email,
                UserName = email,
                FirstName = first,
                LastName = last,
                RegisteredOn = now.AddDays(-70)
            };
            RequireSuccess(await users.CreateAsync(profile, password));
            RequireSuccess(await users.AddToRoleAsync(profile, RoleConstants.User));
            if (accountType == "organizer")
            {
                RequireSuccess(await users.AddToRoleAsync(profile, RoleConstants.Organizer));
            }
            profiles.Add(profile);
        }

        return profiles;
    }

    private async Task<List<Category>> FindOrAddCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = new List<Category>();
        foreach (var template in CategorySeeder.GenerateCategories())
        {
            var category = await db.Categories.OrderBy(row => row.Id)
                .FirstOrDefaultAsync(row => row.Name == template.Name, cancellationToken);
            if (category is null)
            {
                category = new Category { Name = template.Name };
                db.Categories.Add(category);
            }
            categories.Add(category);
        }

        return categories;
    }

    private async Task<List<Venue>> FindOrAddVenuesAsync(CancellationToken cancellationToken)
    {
        var venues = new List<Venue>();
        foreach (var template in VenueSeeder.GenerateVenues().Concat(DemoDataContent.ExtraVenues()))
        {
            var venue = await db.Venues.OrderBy(row => row.Id)
                .FirstOrDefaultAsync(row => row.Name == template.Name && row.City == template.City, cancellationToken);
            if (venue is null)
            {
                venue = new Venue { Name = template.Name, City = template.City, Address = template.Address };
                db.Venues.Add(venue);
            }
            venues.Add(venue);
        }

        return venues;
    }

    private static void RequireSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Demo account initialization failed: " +
                string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }
}
