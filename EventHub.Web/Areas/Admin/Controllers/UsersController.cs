
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using EventHub.Common.Constants;
using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Web.Areas.Admin.Controllers
{
    public class UsersController : AdminBaseController
    {
        private readonly IAdminService adminService;

        public UsersController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
            : base(userManager)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? role,
            string? search)
        {
            var users =
                await adminService.GetAllUsersAsync();

            if (!string.IsNullOrWhiteSpace(role))
            {
                if (role != RoleConstants.User &&
                    role != RoleConstants.Organizer &&
                    role != RoleConstants.Administrator)
                {
                    return BadRequest();
                }

                users = users.Where(u =>
                    u.Roles.Contains(role));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                users = users.Where(u =>
                    u.FullName.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.Role = role;
            ViewBag.Search = search;

            return View(users.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Details(
            string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var model =
                await adminService.GetUserDetailsAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Promote(string id)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            AdminResult result =
                await adminService.PromoteToOrganizerAsync(
                    id, administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Ролята „Организатор“ беше предоставена успешно.");
            }
            else
            {
                SetErrorMessage(GetErrorMessage(result));
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveOrganizer(
            string id)
        {
            string? administratorId = GetUserId();

            if (administratorId == null)
            {
                return Challenge();
            }

            AdminResult result =
                await adminService.RemoveOrganizerRoleAsync(
                    id, administratorId);

            if (result == AdminResult.Unauthorized)
            {
                return Forbid();
            }

            if (result == AdminResult.Success)
            {
                SetSuccessMessage(
                    "Ролята „Организатор“ беше премахната успешно.");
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
                AdminResult.UserNotFound =>
                    "Потребителят не беше намерен.",

                AdminResult.AlreadyOrganizer =>
                    "Този потребител вече е организатор.",

                AdminResult.NotOrganizer =>
                    "Този потребител няма организаторска роля.",

                AdminResult.CannotModifyAdministrator =>
                    "Административните профили са защитени и не могат да бъдат променяни чрез тази операция.",

                AdminResult.CannotModifyOwnAccount =>
                    "Не можете да променяте ролите на собствения си профил.",

                AdminResult.OrganizerHasUpcomingEvents =>
                    "Организаторът има предстоящи или незавършени събития. Ролята не може да бъде премахната.",

                AdminResult.RoleOperationFailed =>
                    "Ролята на потребителя не можа да бъде променена.",

                AdminResult.ConcurrencyConflict =>
                    "Възникна конфликт при обработката. Моля, опитайте отново.",

                _ => "Възникна неочаквана грешка."
            };
        }
    }
}
