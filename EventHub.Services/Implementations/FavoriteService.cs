
using System.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Favorite;

namespace EventHub.Services.Implementations
{
    public class FavoriteService : IFavoriteService
    {
        private readonly ApplicationDbContext dbContext;

        public FavoriteService(
            ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<FavoriteResult> AddAsync(
            int eventId,
            string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return FavoriteResult.UserNotFound;
            }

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
                    return FavoriteResult.UserNotFound;
                }

                Event? existingEvent = await dbContext.Events
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == eventId);

                var eligibility = CheckEventForFavorite(existingEvent, DateTime.UtcNow);
                if (eligibility != FavoriteResult.Success)
                {
                    return eligibility;
                }

                bool alreadyFavorite =
                    await dbContext.FavoriteEvents
                        .AnyAsync(fe =>
                            fe.EventId == eventId &&
                            fe.UserId == userId);

                if (alreadyFavorite)
                {
                    return FavoriteResult.AlreadyFavorite;
                }

                var favorite = CreateFavorite(eventId, userId, DateTime.UtcNow);

                await dbContext.FavoriteEvents
                    .AddAsync(favorite);

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return FavoriteResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return FavoriteResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return FavoriteResult.ConcurrencyConflict;
            }
        }

        public async Task<FavoriteResult> RemoveAsync(
            int eventId,
            string userId)
        {
            try
            {
                int affectedRows = await dbContext.FavoriteEvents
                    .Where(fe =>
                        fe.EventId == eventId &&
                        fe.UserId == userId)
                    .ExecuteDeleteAsync();

                if (affectedRows == 0)
                {
                    return FavoriteResult.FavoriteNotFound;
                }

                return FavoriteResult.Success;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return FavoriteResult.ConcurrencyConflict;
            }
        }

        public async Task<bool> IsFavoriteAsync(
            int eventId,
            string userId)
        {
            return await dbContext.FavoriteEvents
                .AnyAsync(fe =>
                    fe.EventId == eventId &&
                    fe.UserId == userId);
        }

        public async Task<IEnumerable<FavoriteViewModel>>
            GetMyFavoritesAsync(string userId)
        {
            return await dbContext.FavoriteEvents
                .AsNoTracking()
                .Where(fe =>
                    fe.UserId == userId &&
                    fe.Event.IsApproved)
                .OrderByDescending(fe => fe.AddedOn)
                .ThenByDescending(fe => fe.EventId)
                .Select(fe => new FavoriteViewModel
                {
                    Id = fe.EventId,

                    Title = fe.Event.Title,
                    Description = fe.Event.Description,

                    ImageUrl =
                        fe.Event.ImageUrl ?? string.Empty,

                    CategoryName = fe.Event.Category.Name,

                    VenueName = fe.Event.Venue.Name,
                    City = fe.Event.Venue.City,

                    StartDate = fe.Event.StartDate,
                    EndDate = fe.Event.EndDate,
                    CreatedOn = fe.Event.CreatedOn,

                    Capacity = fe.Event.Capacity,

                    IsApproved = fe.Event.IsApproved,
                    IsCancelled = fe.Event.IsCancelled,

                    AddedOn = fe.AddedOn,

                    ReservedSeats = dbContext.Reservations
                        .Count(r =>
                            r.EventId == fe.EventId &&
                            !r.IsCancelled),

                    AverageRating = dbContext.Reviews
                        .Where(r =>
                            r.EventId == fe.EventId)
                        .Average(r =>
                            (double?)r.Rating) ?? 0,

                    ReviewCount = dbContext.Reviews
                        .Count(r =>
                            r.EventId == fe.EventId),

                    IsFavorite = true
                })
                .ToListAsync();
        }

        public async Task<int> GetCountAsync(
            string userId)
        {
            return await dbContext.FavoriteEvents
                .CountAsync(fe =>
                    fe.UserId == userId &&
                    fe.Event.IsApproved);
        }

        private static bool IsConcurrencyError(
            int errorNumber)
        {
            return errorNumber == 1205 ||
                   errorNumber == 1222 ||
                   errorNumber == 2601 ||
                   errorNumber == 2627;
        }

        internal static FavoriteResult CheckEventForFavorite(Event? existingEvent, DateTime now)
        {
            if (existingEvent == null)
            {
                return FavoriteResult.EventNotFound;
            }

            if (existingEvent.IsCancelled)
            {
                return FavoriteResult.EventCancelled;
            }

            if (!existingEvent.IsApproved)
            {
                return FavoriteResult.EventNotApproved;
            }

            if (existingEvent.StartDate <= now)
            {
                return FavoriteResult.EventAlreadyStarted;
            }

            return FavoriteResult.Success;
        }

        internal static FavoriteEvent CreateFavorite(int eventId, string userId, DateTime now)
        {
            return new FavoriteEvent
            {
                EventId = eventId,
                UserId = userId,
                AddedOn = now
            };
        }
    }
}
