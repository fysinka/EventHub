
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
                    "You are not eligible to review this event.");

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
                    "Your review was published successfully.");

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
                    "Your review was updated successfully.");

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
                    "Your review was deleted successfully.");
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
                    "The event could not be found.",

                ReviewResult.EventNotApproved =>
                    "The event has not been approved.",

                ReviewResult.EventCancelled =>
                    "Cancelled events cannot be reviewed.",

                ReviewResult.EventNotEnded =>
                    "You can review this event after it ends.",

                ReviewResult.NoActiveReservation =>
                    "You must have a valid reservation to review this event.",

                ReviewResult.AlreadyReviewed =>
                    "You have already reviewed this event.",

                ReviewResult.CannotReviewOwnEvent =>
                    "You cannot review your own event.",

                ReviewResult.UserNotFound =>
                    "The user account could not be found.",

                ReviewResult.ReviewNotFound =>
                    "The review could not be found.",

                ReviewResult.InvalidData =>
                    "Please enter a valid rating and comment.",

                ReviewResult.ConcurrencyConflict =>
                    "Another operation is in progress. Please try again.",

                _ => "An unexpected review error occurred."
            };
        }
    }
}
