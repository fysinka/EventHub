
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
                    "The Organizer role was assigned successfully.");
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
                    "The Organizer role was removed successfully.");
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
                    "User not found.",

                AdminResult.AlreadyOrganizer =>
                    "This user is already an organizer.",

                AdminResult.NotOrganizer =>
                    "This user is not an organizer.",

                AdminResult.CannotModifyAdministrator =>
                    "Administrator accounts are protected.",

                AdminResult.CannotModifyOwnAccount =>
                    "You cannot modify your own account.",

                AdminResult.OrganizerHasUpcomingEvents =>
                    "This organizer has unfinished events.",

                AdminResult.RoleOperationFailed =>
                    "The role could not be updated.",

                AdminResult.ConcurrencyConflict =>
                    "Please try again.",

                _ => "An unexpected error occurred."
            };
        }
    }
}
