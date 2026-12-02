
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Interfaces
{
    public interface IAdminService
    {
        Task<AdminDashboardViewModel>
            GetDashboardAsync();

        Task<IEnumerable<AdminEventViewModel>>
            GetAllEventsAsync();

        Task<IEnumerable<AdminEventViewModel>>
            GetPendingEventsAsync();

        Task<AdminResult> ApproveEventAsync(
            int eventId,
            string administratorId);

        Task<AdminResult> CancelEventAsync(
            int eventId,
            string administratorId);

        Task<IEnumerable<AdminUserViewModel>>
            GetAllUsersAsync();

        Task<AdminUserViewModel?>
            GetUserDetailsAsync(string userId);

        Task<IEnumerable<AdminUserViewModel>>
            GetUsersByRoleAsync(string role);

        Task<AdminResult> PromoteToOrganizerAsync(
            string userId,
            string administratorId);

        Task<AdminResult> RemoveOrganizerRoleAsync(
            string userId,
            string administratorId);

        Task<IEnumerable<AdminReviewViewModel>>
            GetAllReviewsAsync();

        Task<AdminReviewViewModel?>
            GetReviewDetailsAsync(int reviewId);

        Task<AdminResult> DeleteReviewAsync(
            int reviewId,
            string administratorId);
    }
}
