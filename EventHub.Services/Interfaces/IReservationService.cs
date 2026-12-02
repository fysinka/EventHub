
using EventHub.Web.ViewModels.Reservation;

namespace EventHub.Services.Interfaces
{
    public interface IReservationService
    {
        Task<ReservationResult> ReserveAsync(
            int eventId,
            string userId);

        Task<ReservationResult> CancelAsync(
            int reservationId,
            string userId);

        Task<IEnumerable<ReservationViewModel>>
            GetMyReservationsAsync(string userId);

        Task<bool> HasActiveReservationAsync(
            int eventId,
            string userId);

        Task<int> GetAvailableSeatsAsync(
            int eventId);
    }
}
