
using System.Data;
using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Review;

namespace EventHub.Services.Implementations
{
    public class ReviewService : IReviewService
    {
        private readonly ApplicationDbContext dbContext;

        public ReviewService(
            ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ReviewResult> CreateAsync(
            int eventId,
            string userId,
            ReviewFormViewModel model)
        {
            if (!IsValidModel(model))
            {
                return ReviewResult.InvalidData;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                ReviewResult eligibility =
                    await CheckEligibilityAsync(
                        eventId,
                        userId);

                if (eligibility != ReviewResult.Success)
                {
                    return eligibility;
                }

                bool alreadyReviewed =
                    await dbContext.Reviews
                        .AnyAsync(r =>
                            r.EventId == eventId &&
                            r.UserId == userId);

                if (alreadyReviewed)
                {
                    return ReviewResult.AlreadyReviewed;
                }

                var review = CreateReview(eventId, userId, model, DateTime.UtcNow);

                await dbContext.Reviews.AddAsync(review);

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ReviewResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return ReviewResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return ReviewResult.ConcurrencyConflict;
            }
        }

        public async Task<ReviewResult> EditAsync(
            int reviewId,
            string userId,
            ReviewFormViewModel model)
        {
            if (!IsValidModel(model))
            {
                return ReviewResult.InvalidData;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                Review? review = await dbContext.Reviews
                    .FirstOrDefaultAsync(r =>
                        r.Id == reviewId &&
                        r.UserId == userId);

                if (review == null)
                {
                    return ReviewResult.ReviewNotFound;
                }

                ReviewResult eligibility =
                    await CheckEligibilityAsync(
                        review.EventId,
                        userId);

                if (eligibility != ReviewResult.Success)
                {
                    return eligibility;
                }

                ApplyEdit(review, model, DateTime.UtcNow);

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ReviewResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return ReviewResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return ReviewResult.ConcurrencyConflict;
            }
        }

        public async Task<ReviewResult> DeleteAsync(
            int reviewId,
            string userId)
        {
            try
            {
                int affectedRows = await dbContext.Reviews
                    .Where(r =>
                        r.Id == reviewId &&
                        r.UserId == userId)
                    .ExecuteDeleteAsync();

                if (affectedRows == 0)
                {
                    return ReviewResult.ReviewNotFound;
                }

                return ReviewResult.Success;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return ReviewResult.ConcurrencyConflict;
            }
        }

        public async Task<ReviewFormViewModel?>
            GetForEditAsync(
                int reviewId,
                string userId)
        {
            return await dbContext.Reviews
                .AsNoTracking()
                .Where(r =>
                    r.Id == reviewId &&
                    r.UserId == userId)
                .Select(r => new ReviewFormViewModel
                {
                    Rating = r.Rating,
                    Comment = r.Comment
                })
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<ReviewViewModel>>
            GetEventReviewsAsync(
                int eventId,
                string? userId = null)
        {
            return await BuildReviewQuery(
                    dbContext.Reviews
                        .AsNoTracking()
                        .Where(r =>
                            r.EventId == eventId &&
                            r.Event.IsApproved),
                    userId)
                .ToListAsync();
        }

        public async Task<bool> CanReviewAsync(
            int eventId,
            string userId)
        {
            ReviewResult eligibility =
                await CheckEligibilityAsync(
                    eventId,
                    userId);

            if (eligibility != ReviewResult.Success)
            {
                return false;
            }

            return !await dbContext.Reviews
                .AnyAsync(r =>
                    r.EventId == eventId &&
                    r.UserId == userId);
        }

        public async Task<IEnumerable<ReviewViewModel>>
            GetMyReviewsAsync(string userId)
        {
            return await BuildReviewQuery(
                    dbContext.Reviews
                        .AsNoTracking()
                        .Where(r => r.UserId == userId),
                    userId)
                .ToListAsync();
        }

        private async Task<ReviewResult>
            CheckEligibilityAsync(
                int eventId,
                string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return ReviewResult.UserNotFound;
            }

            bool userExists = await dbContext.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                return ReviewResult.UserNotFound;
            }

            Event? existingEvent = await dbContext.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == eventId);

            var eligibility = CheckEventForReview(existingEvent, userId, DateTime.UtcNow);
            if (eligibility != ReviewResult.Success)
            {
                return eligibility;
            }

            bool hasReservation =
                await dbContext.Reservations
                    .AnyAsync(r =>
                        r.EventId == eventId &&
                        r.UserId == userId &&
                        !r.IsCancelled);

            if (!hasReservation)
            {
                return ReviewResult.NoActiveReservation;
            }

            return ReviewResult.Success;
        }

        private static IQueryable<ReviewViewModel>
            BuildReviewQuery(
                IQueryable<Review> query,
                string? userId)
        {
            return query
                .OrderByDescending(r => r.CreatedOn)
                .ThenByDescending(r => r.Id)
                .Select(r => new ReviewViewModel
                {
                    Id = r.Id,
                    EventId = r.EventId,
                    EventTitle = r.Event.Title,

                    UserId = r.UserId,
                    UserName =
                        r.User.FirstName + " " +
                        r.User.LastName,

                    Rating = r.Rating,
                    Comment = r.Comment,

                    CreatedOn = r.CreatedOn,
                    ModifiedOn = r.ModifiedOn,

                    IsOwner = userId != null &&
                        r.UserId == userId
                });
        }

        private static bool IsValidModel(
            ReviewFormViewModel model)
        {
            return Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                new List<ValidationResult>(),
                validateAllProperties: true);
        }

        private static bool IsConcurrencyError(
            int errorNumber)
        {
            return errorNumber == 1205 ||
                   errorNumber == 1222 ||
                   errorNumber == 2601 ||
                   errorNumber == 2627;
        }

        internal static ReviewResult CheckEventForReview(Event? existingEvent, string userId, DateTime now)
        {
            if (existingEvent == null)
            {
                return ReviewResult.EventNotFound;
            }

            if (existingEvent.IsCancelled)
            {
                return ReviewResult.EventCancelled;
            }

            if (!existingEvent.IsApproved)
            {
                return ReviewResult.EventNotApproved;
            }

            if (existingEvent.EndDate > now)
            {
                return ReviewResult.EventNotEnded;
            }

            if (existingEvent.OrganizerId == userId)
            {
                return ReviewResult.CannotReviewOwnEvent;
            }

            return ReviewResult.Success;
        }

        internal static Review CreateReview(
            int eventId, string userId, ReviewFormViewModel model, DateTime now)
        {
            return new Review
            {
                EventId = eventId,
                UserId = userId,
                Rating = model.Rating,
                Comment = model.Comment.Trim(),
                CreatedOn = now,
                ModifiedOn = null
            };
        }

        internal static void ApplyEdit(Review review, ReviewFormViewModel model, DateTime now)
        {
            review.Rating = model.Rating;
            review.Comment = model.Comment.Trim();
            review.ModifiedOn = now;
        }
    }
}
