
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Web.Areas.Admin.Controllers
{
    public class VenuesController : AdminBaseController
    {
        private readonly IAdminService adminService;

        public VenuesController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
            : base(userManager)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? city)
        {
            var venues =
                await adminService.GetAllVenuesAsync();

            ViewBag.Cities = venues
                .Select(v => v.City)
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                venues = venues.Where(v =>
                    v.Name.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    v.Address.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    v.City.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(city))
            {
                venues = venues.Where(v =>
                    v.City.Equals(
                        city,
                        StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.Search = search;
            ViewBag.City = city;

            return View(venues.ToList());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AdminVenueFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AdminVenueFormViewModel model)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            AdminResult result =
                await adminService.CreateVenueAsync(
                    model,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Мястото беше създадено успешно.");

                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(
                string.Empty,
                GetErrorMessage(result));

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model =
                await adminService.GetVenueForEditAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            ViewBag.VenueId = id;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            AdminVenueFormViewModel model)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            ViewBag.VenueId = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            AdminResult result =
                await adminService.EditVenueAsync(
                    id,
                    model,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.VenueNotFound)
            {
                return NotFound();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Мястото беше редактирано успешно.");

                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(
                string.Empty,
                GetErrorMessage(result));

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
                await adminService.DeleteVenueAsync(
                    id,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Мястото беше изтрито успешно.");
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
                AdminResult.VenueNotFound =>
                    "Мястото не беше намерено.",

                AdminResult.AlreadyExists =>
                    "Място със същото име, адрес и град " +
                    "вече съществува.",

                AdminResult.InvalidData =>
                    "Въведените данни са невалидни.",

                AdminResult.EntityInUse =>
                    "Операцията не може да бъде изпълнена, " +
                    "защото към мястото има свързани събития.",

                AdminResult.ConcurrencyConflict =>
                    "Възникна конфликт. Опитайте отново.",

                AdminResult.Unauthorized =>
                    "Нямате право да извършите тази операция.",

                _ => "Възникна неочаквана грешка."
            };
        }
    }
}
