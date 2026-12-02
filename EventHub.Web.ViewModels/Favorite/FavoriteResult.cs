
namespace EventHub.Web.ViewModels.Favorite
{
    public enum FavoriteResult
    {
        Success = 0,
        EventNotFound = 1,
        EventNotApproved = 2,
        EventCancelled = 3,
        EventAlreadyStarted = 4,
        AlreadyFavorite = 5,
        FavoriteNotFound = 6,
        UserNotFound = 7,
        ConcurrencyConflict = 8
    }
}
