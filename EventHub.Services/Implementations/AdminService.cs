
using System.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Common.Constants;
using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Implementations
{
    public partial class AdminService : IAdminService
    {
        private readonly ApplicationDbContext dbContext;

        private readonly UserManager<ApplicationUser>
            userManager;

        public AdminService(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager)
        {
            this.dbContext = dbContext;
            this.userManager = userManager;
        }

        public async Task<AdminDashboardViewModel>
            GetDashboardAsync()
        {
            DateTime now = DateTime.UtcNow;

            var organizers =
                await userManager.GetUsersInRoleAsync(
                    RoleConstants.Organizer);

            return new AdminDashboardViewModel
            {
                TotalUsers = await dbContext.Users
                    .CountAsync(),

                TotalOrganizers = organizers.Count,

                TotalEvents = await dbContext.Events
                    .CountAsync(),

                ApprovedEvents = await dbContext.Events
                    .CountAsync(e =>
                        e.IsApproved &&
                        !e.IsCancelled),

                PendingEvents = await dbContext.Events
                    .CountAsync(e =>
                        !e.IsApproved &&
                        !e.IsCancelled &&
                        e.StartDate > now),

                CancelledEvents = await dbContext.Events
                    .CountAsync(e => e.IsCancelled),

                UpcomingEvents = await dbContext.Events
                    .CountAsync(e =>
                        e.IsApproved &&
                        !e.IsCancelled &&
                        e.StartDate > now),

                CompletedEvents = await dbContext.Events
                    .CountAsync(e =>
                        e.IsApproved &&
                        !e.IsCancelled &&
                        e.EndDate <= now),

                TotalReservations =
                    await dbContext.Reservations
                        .CountAsync(),

                ActiveReservations =
                    await dbContext.Reservations
                        .CountAsync(r =>
                            !r.IsCancelled &&
                            !r.Event.IsCancelled &&
                            r.Event.StartDate > now),

                CancelledReservations =
                    await dbContext.Reservations
                        .CountAsync(r => r.IsCancelled),

                TotalReviews = await dbContext.Reviews
                    .CountAsync(),

                TotalCategories =
                    await dbContext.Categories
                        .CountAsync(),

                TotalVenues = await dbContext.Venues
                    .CountAsync(),

                TotalFavorites =
                    await dbContext.FavoriteEvents
                        .CountAsync(),

                AverageRating = await dbContext.Reviews
                    .AverageAsync(r =>
                        (double?)r.Rating) ?? 0
            };
        }

        public async Task<IEnumerable<AdminEventViewModel>>
            GetAllEventsAsync()
        {
            return await BuildAdminEventQuery(
                    dbContext.Events.AsNoTracking())
                .ToListAsync();
        }

        public async Task<IEnumerable<AdminEventViewModel>>
            GetPendingEventsAsync()
        {
            DateTime now = DateTime.UtcNow;

            return await BuildAdminEventQuery(
                    dbContext.Events
                        .AsNoTracking()
                        .Where(e =>
                            !e.IsApproved &&
                            !e.IsCancelled &&
                            e.StartDate > now))
                .ToListAsync();
        }

        public async Task<AdminResult> ApproveEventAsync(
            int eventId,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                Event? existingEvent =
                    await dbContext.Events
                        .FirstOrDefaultAsync(e =>
                            e.Id == eventId);

                var result = ApproveEvent(existingEvent, DateTime.UtcNow);
                if (result != AdminResult.Success)
                {
                    return result;
                }

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return AdminResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
        }

        public async Task<AdminResult> CancelEventAsync(
            int eventId,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                Event? existingEvent =
                    await dbContext.Events
                        .FirstOrDefaultAsync(e =>
                            e.Id == eventId);

                DateTime now = DateTime.UtcNow;
                var result = CheckEventIsOpen(existingEvent, now);
                if (result != AdminResult.Success)
                {
                    return result;
                }

                existingEvent!.IsCancelled = true;

                await dbContext.Reservations
                    .Where(r =>
                        r.EventId == eventId &&
                        !r.IsCancelled)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            r => r.IsCancelled,
                            true)
                        .SetProperty(
                            r => r.CancelledOn,
                            (DateTime?)now));

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return AdminResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
        }

        private IQueryable<AdminEventViewModel>
            BuildAdminEventQuery(
                IQueryable<Event> query)
        {
            return query
                .OrderByDescending(e => e.CreatedOn)
                .ThenByDescending(e => e.Id)
                .Select(e => new AdminEventViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,

                    ImageUrl =
                        e.ImageUrl ?? string.Empty,

                    CategoryName = e.Category.Name,

                    VenueName = e.Venue.Name,
                    VenueAddress = e.Venue.Address,
                    City = e.Venue.City,

                    OrganizerId = e.OrganizerId,

                    OrganizerName =
                        e.Organizer.FirstName + " " +
                        e.Organizer.LastName,

                    OrganizerEmail =
                        e.Organizer.Email ?? string.Empty,

                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    CreatedOn = e.CreatedOn,

                    Capacity = e.Capacity,

                    IsApproved = e.IsApproved,
                    IsCancelled = e.IsCancelled,

                    ReservedSeats =
                        dbContext.Reservations
                            .Count(r =>
                                r.EventId == e.Id &&
                                !r.IsCancelled),

                    AverageRating = dbContext.Reviews
                        .Where(r => r.EventId == e.Id)
                        .Average(r =>
                            (double?)r.Rating) ?? 0,

                    ReviewCount = dbContext.Reviews
                        .Count(r => r.EventId == e.Id)
                });
        }

        private async Task<bool> IsAdministratorAsync(
            string administratorId)
        {
            if (string.IsNullOrWhiteSpace(
                    administratorId))
            {
                return false;
            }

            ApplicationUser? user =
                await userManager.FindByIdAsync(
                    administratorId);

            if (user == null)
            {
                return false;
            }

            return await userManager.IsInRoleAsync(
                user,
                RoleConstants.Administrator);
        }

        private static bool IsConcurrencyError(
            int errorNumber)
        {
            return errorNumber == 1205 ||
                   errorNumber == 1222 ||
                   errorNumber == 2601 ||
                   errorNumber == 2627;
        }

        internal static AdminResult CheckEventIsOpen(Event? existingEvent, DateTime now)
        {
            if (existingEvent == null)
            {
                return AdminResult.EventNotFound;
            }

            if (existingEvent.IsCancelled)
            {
                return AdminResult
                    .EventAlreadyCancelled;
            }

            if (existingEvent.StartDate <= now)
            {
                return AdminResult
                    .EventAlreadyStarted;
            }

            return AdminResult.Success;
        }

        internal static AdminResult ApproveEvent(Event? existingEvent, DateTime now)
        {
            var result = CheckEventIsOpen(existingEvent, now);
            if (result != AdminResult.Success)
            {
                return result;
            }

            if (existingEvent!.IsApproved)
            {
                return AdminResult
                    .EventAlreadyApproved;
            }

            existingEvent!.IsApproved = true;

            return AdminResult.Success;
        }
    }
}
