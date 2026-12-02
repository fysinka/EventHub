
using EventHub.Web.ViewModels.Review;

namespace EventHub.Services.Interfaces
{
    public interface IReviewService
    {
        Task<ReviewResult> CreateAsync(
            int eventId,
            string userId,
            ReviewFormViewModel model);

        Task<ReviewResult> EditAsync(
            int reviewId,
            string userId,
            ReviewFormViewModel model);

        Task<ReviewResult> DeleteAsync(
            int reviewId,
            string userId);

        Task<ReviewFormViewModel?> GetForEditAsync(
            int reviewId,
            string userId);

        Task<IEnumerable<ReviewViewModel>>
            GetEventReviewsAsync(
                int eventId,
                string? userId = null);

        Task<bool> CanReviewAsync(
            int eventId,
            string userId);

        Task<IEnumerable<ReviewViewModel>>
            GetMyReviewsAsync(string userId);
    }
}
