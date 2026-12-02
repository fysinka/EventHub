
namespace EventHub.Web.ViewModels.Review
{
    public enum ReviewResult
    {
        Success = 0,
        EventNotFound = 1,
        EventNotApproved = 2,
        EventCancelled = 3,
        EventNotEnded = 4,
        NoActiveReservation = 5,
        AlreadyReviewed = 6,
        CannotReviewOwnEvent = 7,
        UserNotFound = 8,
        ReviewNotFound = 9,
        InvalidData = 10,
        ConcurrencyConflict = 11
    }
}
