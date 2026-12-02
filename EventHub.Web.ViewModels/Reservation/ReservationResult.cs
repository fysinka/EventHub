
namespace EventHub.Web.ViewModels.Reservation
{
    public enum ReservationResult
    {
        Success = 0,
        EventNotFound = 1,
        EventNotApproved = 2,
        EventCancelled = 3,
        EventAlreadyStarted = 4,
        AlreadyReserved = 5,
        NoAvailableSeats = 6,
        CannotReserveOwnEvent = 7,
        UserNotFound = 8,
        ReservationNotFound = 9,
        ReservationAlreadyCancelled = 10,
        CannotCancelReservation = 11,
        ConcurrencyConflict = 12
    }
}
