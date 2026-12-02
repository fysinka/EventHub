
using EventHub.Web.ViewModels.Event;

namespace EventHub.Services.Interfaces
{
    public interface IEventService
    {
        Task<EventQueryViewModel> GetAllAsync(
            EventQueryViewModel query,
            string? userId = null);

        Task<EventDetailsViewModel?> GetDetailsAsync(
            int eventId,
            string? userId = null);

        Task<int> CreateAsync(
            EventFormViewModel model,
            string organizerId);

        Task<EventFormViewModel?> GetForEditAsync(
            int eventId,
            string organizerId);

        Task<bool> EditAsync(
            int eventId,
            EventFormViewModel model,
            string organizerId);

        Task<bool> CancelAsync(
            int eventId,
            string organizerId);

        Task<bool> ExistsAsync(int eventId);

        Task<bool> IsOrganizerAsync(
            int eventId,
            string userId);

        Task<IEnumerable<EventAllViewModel>> GetMyEventsAsync(
            string organizerId);
    }
}
