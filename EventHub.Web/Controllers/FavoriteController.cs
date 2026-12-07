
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
                    "Събитието беше добавено в любими.");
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
                    "Събитието беше премахнато от любими.");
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
                    "Събитието не беше намерено.",

                FavoriteResult.EventNotApproved =>
                    "Събитието все още не е одобрено.",

                FavoriteResult.EventCancelled =>
                    "Събитието е отменено.",

                FavoriteResult.EventAlreadyStarted =>
                    "Събитието вече е започнало.",

                FavoriteResult.AlreadyFavorite =>
                    "Събитието вече е в любимите ви.",

                FavoriteResult.FavoriteNotFound =>
                    "Събитието не е намерено сред любимите ви.",

                FavoriteResult.UserNotFound =>
                    "Потребителят не беше намерен.",

                FavoriteResult.ConcurrencyConflict =>
                    "Възникна конфликт. Моля, опитайте отново.",

                _ => "An unexpected error occurred."
            };
        }
    }
}
