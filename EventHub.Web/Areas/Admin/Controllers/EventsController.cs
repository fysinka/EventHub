
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Web.Areas.Admin.Controllers
{
    public class EventsController : AdminBaseController
    {
        private readonly IAdminService adminService;

        public EventsController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
            : base(userManager)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status)
        {
            var events =
                await adminService.GetAllEventsAsync();

            DateTime now = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                events = events.Where(e =>
                    e.Title.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    e.OrganizerName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    e.CategoryName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    e.City.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase));
            }

            events = status switch
            {
                "Pending" => events.Where(e =>
                    !e.IsApproved &&
                    !e.IsCancelled &&
                    e.StartDate > now),

                "Approved" => events.Where(e =>
                    e.IsApproved &&
                    !e.IsCancelled),

                "Cancelled" => events.Where(e =>
                    e.IsCancelled),

                "Completed" => events.Where(e =>
                    e.IsApproved &&
                    !e.IsCancelled &&
                    e.EndDate <= now),

                "Upcoming" => events.Where(e =>
                    e.IsApproved &&
                    !e.IsCancelled &&
                    e.StartDate > now),

                _ => events
            };

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(events.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Pending()
        {
            var model =
                await adminService.GetPendingEventsAsync();

            ViewBag.Status = "Pending";

            return View("Index", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            AdminResult result =
                await adminService.ApproveEventAsync(
                    id,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.EventNotFound)
            {
                return NotFound();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Събитието беше одобрено успешно.");
            }
            else
            {
                SetErrorMessage(
                    GetErrorMessage(result));
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            AdminResult result =
                await adminService.CancelEventAsync(
                    id,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.EventNotFound)
            {
                return NotFound();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Събитието и всички негови активни резервации бяха отменени успешно.");
            }
            else
            {
                SetErrorMessage(
                    GetErrorMessage(result));
            }

            return RedirectToAction(nameof(Index));
        }

        private static string GetErrorMessage(
            AdminResult result)
        {
            return result switch
            {
                AdminResult.EventNotFound =>
                    "Събитието не беше намерено.",

                AdminResult.EventAlreadyApproved =>
                    "Това събитие вече е одобрено.",

                AdminResult.EventAlreadyCancelled =>
                    "Това събитие вече е отменено.",

                AdminResult.EventAlreadyStarted =>
                    "Това събитие вече е започнало.",

                AdminResult.Unauthorized =>
                    "Нямате право да извършите тази операция.",

                AdminResult.ConcurrencyConflict =>
                    "Възникна конфликт при обработката. Моля, опитайте отново.",

                _ => "Възникна неочаквана грешка."
            };
        }
    }
}
