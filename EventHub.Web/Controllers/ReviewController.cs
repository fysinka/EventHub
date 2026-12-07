
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Review;

namespace EventHub.Web.Controllers
{
    [Authorize]
    public class ReviewController : BaseController
    {
        private readonly IReviewService reviewService;

        public ReviewController(
            IReviewService reviewService)
        {
            this.reviewService = reviewService;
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
                await reviewService
                    .GetMyReviewsAsync(userId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int id)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            bool canReview =
                await reviewService.CanReviewAsync(
                    id, userId);

            if (!canReview)
            {
                SetErrorMessage(
                    "Нямате право да публикувате отзив за това събитие.");

                return RedirectToAction(
                    "Details",
                    "Event",
                    new { id });
            }

            ViewBag.EventId = id;

            ReviewFormViewModel model =
                new ReviewFormViewModel
                {
                    Rating = 5
                };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int id,
            ReviewFormViewModel model)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ViewBag.EventId = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ReviewResult result =
                await reviewService.CreateAsync(
                    id, userId, model);

            if (result == ReviewResult.Success)
            {
                SetSuccessMessage(
                    "Отзивът беше публикуван успешно.");

                return RedirectToAction(
                    "Details",
                    "Event",
                    new { id });
            }

            if (result == ReviewResult.EventNotFound)
            {
                return NotFound();
            }

            if (result == ReviewResult.UserNotFound)
            {
                return Forbid();
            }

            ModelState.AddModelError(
                string.Empty,
                GetReviewErrorMessage(result));

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ReviewFormViewModel? model =
                await reviewService.GetForEditAsync(
                    id, userId);

            if (model == null)
            {
                return NotFound();
            }

            ViewBag.ReviewId = id;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ReviewFormViewModel model)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ReviewFormViewModel? existingReview =
                await reviewService.GetForEditAsync(
                    id, userId);

            if (existingReview == null)
            {
                return NotFound();
            }

            ViewBag.ReviewId = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            ReviewResult result =
                await reviewService.EditAsync(
                    id, userId, model);

            if (result == ReviewResult.Success)
            {
                SetSuccessMessage(
                    "Отзивът беше редактиран успешно.");

                return RedirectToAction(nameof(Mine));
            }

            if (result == ReviewResult.ReviewNotFound)
            {
                return NotFound();
            }

            if (result == ReviewResult.UserNotFound)
            {
                return Forbid();
            }

            ModelState.AddModelError(
                string.Empty,
                GetReviewErrorMessage(result));

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            string? userId = GetUserId();

            if (userId == null)
            {
                return Challenge();
            }

            ReviewResult result =
                await reviewService.DeleteAsync(
                    id, userId);

            if (result == ReviewResult.Success)
            {
                SetSuccessMessage(
                    "Отзивът беше изтрит успешно.");
            }
            else
            {
                SetErrorMessage(
                    GetReviewErrorMessage(result));
            }

            return RedirectToAction(nameof(Mine));
        }

        private static string GetReviewErrorMessage(
            ReviewResult result)
        {
            return result switch
            {
                ReviewResult.EventNotFound =>
                    "Събитието не беше намерено.",

                ReviewResult.EventNotApproved =>
                    "Събитието не е одобрено.",

                ReviewResult.EventCancelled =>
                    "Събитието е отменено.",

                ReviewResult.EventNotEnded =>
                    "Можете да оставите отзив след края на събитието.",

                ReviewResult.NoActiveReservation =>
                    "Трябва да имате неотменена резервация, за да оцените това събитие.",

                ReviewResult.AlreadyReviewed =>
                    "Вече сте публикували отзив за това събитие.",

                ReviewResult.CannotReviewOwnEvent =>
                    "Не можете да оценявате собственото си събитие.",

                ReviewResult.UserNotFound =>
                    "Потребителският профил не беше намерен.",

                ReviewResult.ReviewNotFound =>
                    "Отзивът не беше намерен.",

                ReviewResult.InvalidData =>
                    "Моля, въведете валидна оценка и коментар.",

                ReviewResult.ConcurrencyConflict =>
                    "Възникна конфликт при обработката. Моля, опитайте отново.",

                _ => "Възникна неочаквана грешка при обработката на отзива."
            };
        }
    }
}
