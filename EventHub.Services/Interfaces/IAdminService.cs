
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
    }
}
