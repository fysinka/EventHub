
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Reservation;

namespace EventHub.Web.Controllers
{
    [Authorize]
    public class ReservationController : BaseController
    {
        private readonly IReservationService
            reservationService;

        public ReservationController(
            IReservationService reservationService)
        {
            this.reservationService =
                reservationService;
        }

        [HttpGet]
        public async Task<IActionResult> Mine()
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            var model =
                await reservationService
                    .GetMyReservationsAsync(userId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reserve(int id)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ReservationResult result =
                await reservationService
                    .ReserveAsync(id, userId);

            if (result == ReservationResult.Success)
            {
                SetSuccessMessage(
                    "Резервацията беше направена успешно.");

                return RedirectToAction(nameof(Mine));
            }

            if (result == ReservationResult.EventNotFound)
            {
                return NotFound();
            }

            if (result == ReservationResult.UserNotFound)
            {
                return Forbid();
            }

            SetErrorMessage(
                GetReservationErrorMessage(result));

            if (result == ReservationResult.EventNotApproved)
            {
                return RedirectToAction(
                    "All", "Event");
            }

            return RedirectToAction(
                "Details",
                "Event",
                new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ReservationResult result =
                await reservationService
                    .CancelAsync(id, userId);

            if (result == ReservationResult.Success)
            {
                SetSuccessMessage(
                    "Резервацията беше отменена успешно.");
            }
            else
            {
                SetErrorMessage(
                    GetReservationErrorMessage(result));
            }

            return RedirectToAction(nameof(Mine));
        }

        private static string GetReservationErrorMessage(
            ReservationResult result)
        {
            return result switch
            {
                ReservationResult.EventNotFound =>
                    "Събитието не беше намерено.",

                ReservationResult.EventNotApproved =>
                    "Събитието все още не е одобрено.",

                ReservationResult.EventCancelled =>
                    "Събитието е отменено.",

                ReservationResult.EventAlreadyStarted =>
                    "Събитието вече е започнало.",

                ReservationResult.AlreadyReserved =>
                    "Вече имате резервация за това събитие.",

                ReservationResult.NoAvailableSeats =>
                    "Няма свободни места.",

                ReservationResult.CannotReserveOwnEvent =>
                    "Не можете да резервирате собственото си събитие.",

                ReservationResult.UserNotFound =>
                    "Потребителят не беше намерен.",

                ReservationResult.ReservationNotFound =>
                    "Резервацията не беше намерена.",

                ReservationResult.ReservationAlreadyCancelled =>
                    "Резервацията вече е отменена.",

                ReservationResult.CannotCancelReservation =>
                    "Резервацията не може да бъде отменена.",

                ReservationResult.ConcurrencyConflict =>
                    "Възникна конфликт. Моля, опитайте отново.",

                _ => "An unexpected reservation error occurred."
            };
        }
    }
}
