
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
                    "Your reservation was successful.");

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
                    "Your reservation was cancelled.");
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
                    "The event could not be found.",

                ReservationResult.EventNotApproved =>
                    "This event has not been approved.",

                ReservationResult.EventCancelled =>
                    "This event has been cancelled.",

                ReservationResult.EventAlreadyStarted =>
                    "This event has already started.",

                ReservationResult.AlreadyReserved =>
                    "You already have a reservation for this event.",

                ReservationResult.NoAvailableSeats =>
                    "There are no available seats.",

                ReservationResult.CannotReserveOwnEvent =>
                    "You cannot reserve a place at your own event.",

                ReservationResult.UserNotFound =>
                    "The user account could not be found.",

                ReservationResult.ReservationNotFound =>
                    "The reservation could not be found.",

                ReservationResult.ReservationAlreadyCancelled =>
                    "This reservation is already cancelled.",

                ReservationResult.CannotCancelReservation =>
                    "This reservation can no longer be cancelled.",

                ReservationResult.ConcurrencyConflict =>
                    "Another operation is in progress. Please try again.",

                _ => "An unexpected reservation error occurred."
            };
        }
    }
}
