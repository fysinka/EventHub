
using System.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Reservation;

namespace EventHub.Services.Implementations
{
    public class ReservationService : IReservationService
    {
        private readonly ApplicationDbContext dbContext;

        public ReservationService(
            ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ReservationResult> ReserveAsync(
            int eventId,
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ReservationResult.UserNotFound;
            }

            Reservation? reservation = null;
            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                bool userExists = await dbContext.Users
                    .AnyAsync(u => u.Id == userId);

                if (!userExists)
                {
                    return ReservationResult.UserNotFound;
                }

                Event? existingEvent = await dbContext.Events
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == eventId);

                if (existingEvent == null)
                {
                    return ReservationResult.EventNotFound;
                }

                if (existingEvent.IsCancelled)
                {
                    return ReservationResult.EventCancelled;
                }

                if (!existingEvent.IsApproved)
                {
                    return ReservationResult.EventNotApproved;
                }

                if (existingEvent.StartDate <= DateTime.UtcNow)
                {
                    return ReservationResult.EventAlreadyStarted;
                }

                if (existingEvent.OrganizerId == userId)
                {
                    return ReservationResult.CannotReserveOwnEvent;
                }

                bool alreadyReserved =
                    await dbContext.Reservations
                        .AnyAsync(r =>
                            r.EventId == eventId &&
                            r.UserId == userId &&
                            !r.IsCancelled);

                if (alreadyReserved)
                {
                    return ReservationResult.AlreadyReserved;
                }

                int reservedSeats =
                    await dbContext.Reservations
                        .CountAsync(r =>
                            r.EventId == eventId &&
                            !r.IsCancelled);

                if (reservedSeats >= existingEvent.Capacity)
                {
                    return ReservationResult.NoAvailableSeats;
                }

                reservation = new Reservation
                {
                    UserId = userId,
                    EventId = eventId,
                    ReservedOn = DateTime.UtcNow,
                    IsCancelled = false,
                    CancelledOn = null
                };

                await dbContext.Reservations
                    .AddAsync(reservation);

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ReservationResult.Success;
            }
            catch (Exception ex) when (IsConcurrencyError(ex))
            {
                if (reservation is not null)
                {
                    dbContext.Entry(reservation).State = EntityState.Detached;
                }

                return ReservationResult.ConcurrencyConflict;
            }
        }

        public async Task<ReservationResult> CancelAsync(
            int reservationId,
            string userId)
        {
            Reservation? reservation = null;
            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                reservation =
                    await dbContext.Reservations
                        .Include(r => r.Event)
                        .FirstOrDefaultAsync(r =>
                            r.Id == reservationId &&
                            r.UserId == userId);

                if (reservation == null)
                {
                    return ReservationResult.ReservationNotFound;
                }

                if (reservation.IsCancelled)
                {
                    return ReservationResult
                        .ReservationAlreadyCancelled;
                }

                if (reservation.Event.IsCancelled)
                {
                    return ReservationResult.EventCancelled;
                }

                if (reservation.Event.StartDate <= DateTime.UtcNow)
                {
                    return ReservationResult
                        .CannotCancelReservation;
                }

                reservation.IsCancelled = true;
                reservation.CancelledOn = DateTime.UtcNow;

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ReservationResult.Success;
            }
            catch (Exception ex) when (IsConcurrencyError(ex))
            {
                if (reservation is not null)
                {
                    dbContext.Entry(reservation).State = EntityState.Detached;
                }

                return ReservationResult.ConcurrencyConflict;
            }
        }

        public async Task<IEnumerable<ReservationViewModel>>
            GetMyReservationsAsync(string userId)
        {
            return await dbContext.Reservations
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.ReservedOn)
                .ThenByDescending(r => r.Id)
                .Select(r => new ReservationViewModel
                {
                    Id = r.Id,
                    EventId = r.EventId,

                    EventTitle = r.Event.Title,
                    ImageUrl =
                        r.Event.ImageUrl ?? string.Empty,

                    CategoryName = r.Event.Category.Name,

                    VenueName = r.Event.Venue.Name,
                    VenueAddress = r.Event.Venue.Address,
                    City = r.Event.Venue.City,

                    StartDate = r.Event.StartDate,
                    EndDate = r.Event.EndDate,

                    ReservedOn = r.ReservedOn,
                    CancelledOn = r.CancelledOn,

                    IsCancelled = r.IsCancelled,
                    IsEventCancelled = r.Event.IsCancelled,
                    IsEventApproved = r.Event.IsApproved
                })
                .ToListAsync();
        }

        public async Task<bool> HasActiveReservationAsync(
            int eventId,
            string userId)
        {
            return await dbContext.Reservations
                .AnyAsync(r =>
                    r.EventId == eventId &&
                    r.UserId == userId &&
                    !r.IsCancelled);
        }

        public async Task<int> GetAvailableSeatsAsync(
            int eventId)
        {
            DateTime now = DateTime.UtcNow;

            int? availableSeats = await dbContext.Events
                .AsNoTracking()
                .Where(e =>
                    e.Id == eventId &&
                    e.IsApproved &&
                    !e.IsCancelled &&
                    e.StartDate > now)
                .Select(e => (int?)(
                    e.Capacity -
                    dbContext.Reservations.Count(r =>
                        r.EventId == e.Id &&
                        !r.IsCancelled)))
                .FirstOrDefaultAsync();

            return Math.Max(0, availableSeats ?? 0);
        }

        private static bool IsConcurrencyError(Exception exception)
        {
            // The SQL Server execution strategy can wrap the provider error in another exception.
            for (Exception? cause = exception; cause is not null; cause = cause.InnerException)
            {
                if (cause is SqlException { Number: 1205 or 1222 or 2601 or 2627 })
                {
                    return true;
                }
            }

            return false;
        }
    }
}
