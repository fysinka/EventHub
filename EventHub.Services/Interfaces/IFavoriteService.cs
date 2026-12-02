
using EventHub.Web.ViewModels.Favorite;

namespace EventHub.Services.Interfaces
{
    public interface IFavoriteService
    {
        Task<FavoriteResult> AddAsync(
            int eventId,
            string userId);

        Task<FavoriteResult> RemoveAsync(
            int eventId,
            string userId);

        Task<bool> IsFavoriteAsync(
            int eventId,
            string userId);

        Task<IEnumerable<FavoriteViewModel>>
            GetMyFavoritesAsync(string userId);

        Task<int> GetCountAsync(string userId);
    }
}
