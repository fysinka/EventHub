
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Web.Areas.Admin.Controllers
{
    public class ReviewsController : AdminBaseController
    {
        private readonly IAdminService adminService;

        public ReviewsController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
            : base(userManager)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? rating)
        {
            var reviews =
                await adminService.GetAllReviewsAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                reviews = reviews.Where(r =>
                    r.EventTitle.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    r.UserName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    r.Comment.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase));
            }

            if (rating.HasValue)
            {
                if (rating.Value < 1 || rating.Value > 5)
                {
                    return BadRequest();
                }

                reviews = reviews.Where(r =>
                    r.Rating == rating.Value);
            }

            ViewBag.Search = search;
            ViewBag.Rating = rating;

            return View(reviews.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model =
                await adminService.GetReviewDetailsAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            AdminResult result =
                await adminService.DeleteReviewAsync(
                    id,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Отзивът беше изтрит успешно.");
            }
            else
            {
                SetErrorMessage(GetErrorMessage(result));
            }

            return RedirectToAction(nameof(Index));
        }

        private static string GetErrorMessage(
            AdminResult result)
        {
            return result switch
            {
                AdminResult.ReviewNotFound =>
                    "Отзивът не беше намерен.",

                AdminResult.Unauthorized =>
                    "Нямате право да извършите тази операция.",

                AdminResult.ConcurrencyConflict =>
                    "Възникна конфликт. Опитайте отново.",

                _ => "Възникна неочаквана грешка."
            };
        }
    }
}
