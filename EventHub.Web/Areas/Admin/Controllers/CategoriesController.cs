
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Web.Areas.Admin.Controllers
{
    public class CategoriesController : AdminBaseController
    {
        private readonly IAdminService adminService;

        public CategoriesController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
            : base(userManager)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var categories =
                await adminService.GetAllCategoriesAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                categories = categories.Where(c =>
                    c.Name.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.Search = search;

            return View(categories.ToList());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AdminCategoryFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AdminCategoryFormViewModel model)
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
                await adminService.CreateCategoryAsync(
                    model,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Категорията беше създадена успешно.");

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
                await adminService.GetCategoryForEditAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            ViewBag.CategoryId = id;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            AdminCategoryFormViewModel model)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            ViewBag.CategoryId = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            AdminResult result =
                await adminService.EditCategoryAsync(
                    id,
                    model,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.CategoryNotFound)
            {
                return NotFound();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Категорията беше редактирана успешно.");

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
                await adminService.DeleteCategoryAsync(
                    id,
                    administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Категорията беше изтрита успешно.");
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
                AdminResult.CategoryNotFound =>
                    "Категорията не беше намерена.",

                AdminResult.AlreadyExists =>
                    "Категория с това име вече съществува.",

                AdminResult.InvalidData =>
                    "Въведените данни са невалидни.",

                AdminResult.EntityInUse =>
                    "Категорията не може да бъде изтрита, " +
                    "защото към нея има свързани събития.",

                AdminResult.ConcurrencyConflict =>
                    "Възникна конфликт. Опитайте отново.",

                AdminResult.Unauthorized =>
                    "Нямате право да извършите тази операция.",

                _ => "Възникна неочаквана грешка."
            };
        }
    }
}
