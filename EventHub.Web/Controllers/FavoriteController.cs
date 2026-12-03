
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Favorite;

namespace EventHub.Web.Controllers
{
    [Authorize]
    public class FavoriteController : BaseController
    {
        private readonly IFavoriteService favoriteService;

        public FavoriteController(
            IFavoriteService favoriteService)
        {
            this.favoriteService = favoriteService;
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
                await favoriteService
                    .GetMyFavoritesAsync(userId);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int id)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            FavoriteResult result =
                await favoriteService
                    .AddAsync(id, userId);

            if (result == FavoriteResult.Success)
            {
                SetSuccessMessage(
                    "Event added to your favorites.");
            }
            else if (result == FavoriteResult.EventNotFound)
            {
                return NotFound();
            }
            else if (result == FavoriteResult.UserNotFound)
            {
                return Forbid();
            }
            else
            {
                SetErrorMessage(
                    GetFavoriteErrorMessage(result));
            }

            if (result == FavoriteResult.EventNotApproved)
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
        public async Task<IActionResult> Remove(
            int id,
            bool fromFavorites = false)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            FavoriteResult result =
                await favoriteService
                    .RemoveAsync(id, userId);

            if (result == FavoriteResult.Success)
            {
                SetSuccessMessage(
                    "Event removed from your favorites.");
            }
            else
            {
                SetErrorMessage(
                    GetFavoriteErrorMessage(result));
            }

            if (fromFavorites)
            {
                return RedirectToAction(nameof(Mine));
            }

            return RedirectToAction(
                "Details",
                "Event",
                new { id });
        }

        private static string GetFavoriteErrorMessage(
            FavoriteResult result)
        {
            return result switch
            {
                FavoriteResult.EventNotFound =>
                    "The event could not be found.",

                FavoriteResult.EventNotApproved =>
                    "This event has not been approved.",

                FavoriteResult.EventCancelled =>
                    "This event has been cancelled.",

                FavoriteResult.EventAlreadyStarted =>
                    "This event has already started.",

                FavoriteResult.AlreadyFavorite =>
                    "This event is already in your favorites.",

                FavoriteResult.FavoriteNotFound =>
                    "This event is not in your favorites.",

                FavoriteResult.UserNotFound =>
                    "The user account could not be found.",

                FavoriteResult.ConcurrencyConflict =>
                    "Another operation is in progress. Please try again.",

                _ => "An unexpected error occurred."
            };
        }
    }
}
