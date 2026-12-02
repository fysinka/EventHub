
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Data.Models;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Implementations
{
    public partial class AdminService
    {
        public async Task<IEnumerable<AdminReviewViewModel>>
            GetAllReviewsAsync()
        {
            return await BuildAdminReviewQuery(
                    dbContext.Reviews.AsNoTracking())
                .ToListAsync();
        }

        public async Task<AdminReviewViewModel?>
            GetReviewDetailsAsync(int reviewId)
        {
            return await BuildAdminReviewQuery(
                    dbContext.Reviews
                        .AsNoTracking()
                        .Where(r => r.Id == reviewId))
                .FirstOrDefaultAsync();
        }

        public async Task<AdminResult> DeleteReviewAsync(
            int reviewId,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            try
            {
                int affectedRows = await dbContext.Reviews
                    .Where(r => r.Id == reviewId)
                    .ExecuteDeleteAsync();

                if (affectedRows == 0)
                {
                    return AdminResult.ReviewNotFound;
                }

                return AdminResult.Success;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
        }

        private IQueryable<AdminReviewViewModel>
            BuildAdminReviewQuery(
                IQueryable<Review> query)
        {
            return query
                .OrderByDescending(r => r.CreatedOn)
                .ThenByDescending(r => r.Id)
                .Select(r => new AdminReviewViewModel
                {
                    Id = r.Id,

                    EventId = r.EventId,
                    EventTitle = r.Event.Title,

                    UserId = r.UserId,

                    UserName =
                        r.User.FirstName + " " +
                        r.User.LastName,

                    UserEmail =
                        r.User.Email ?? string.Empty,

                    Rating = r.Rating,
                    Comment = r.Comment,

                    CreatedOn = r.CreatedOn,
                    ModifiedOn = r.ModifiedOn,

                    IsEventApproved =
                        r.Event.IsApproved,

                    IsEventCancelled =
                        r.Event.IsCancelled
                });
        }
    }
}
