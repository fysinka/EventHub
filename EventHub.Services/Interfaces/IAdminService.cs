
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Interfaces
{
    public interface IAdminService
    {
        // Dashboard

        Task<AdminDashboardViewModel>
            GetDashboardAsync();

        // Events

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

        // Users and roles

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

        // Reviews

        Task<IEnumerable<AdminReviewViewModel>>
            GetAllReviewsAsync();

        Task<AdminReviewViewModel?>
            GetReviewDetailsAsync(int reviewId);

        Task<AdminResult> DeleteReviewAsync(
            int reviewId,
            string administratorId);

        // Categories

        Task<IEnumerable<AdminCategoryViewModel>>
            GetAllCategoriesAsync();

        Task<AdminCategoryFormViewModel?>
            GetCategoryForEditAsync(int categoryId);

        Task<AdminResult> CreateCategoryAsync(
            AdminCategoryFormViewModel model,
            string administratorId);

        Task<AdminResult> EditCategoryAsync(
            int categoryId,
            AdminCategoryFormViewModel model,
            string administratorId);

        Task<AdminResult> DeleteCategoryAsync(
            int categoryId,
            string administratorId);

        // Venues

        Task<IEnumerable<AdminVenueViewModel>>
            GetAllVenuesAsync();

        Task<AdminVenueFormViewModel?>
            GetVenueForEditAsync(int venueId);

        Task<AdminResult> CreateVenueAsync(
            AdminVenueFormViewModel model,
            string administratorId);

        Task<AdminResult> EditVenueAsync(
            int venueId,
            AdminVenueFormViewModel model,
            string administratorId);

        Task<AdminResult> DeleteVenueAsync(
            int venueId,
            string administratorId);
    }
}
