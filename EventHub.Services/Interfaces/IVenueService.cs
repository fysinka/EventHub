
using EventHub.Web.ViewModels.Venue;

namespace EventHub.Services.Interfaces
{
    public interface IVenueService
    {
        Task<IEnumerable<VenueViewModel>> GetAllAsync();

        Task<bool> ExistsAsync(int id);

        Task<IEnumerable<string>> GetAllCitiesAsync();
    }
}
