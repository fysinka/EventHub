
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using EventHub.Common.Constants;
using EventHub.Data;
using EventHub.Data.Models;

namespace EventHub.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class DeletePersonalDataModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly SignInManager<ApplicationUser> _signInManager;

        private readonly ILogger<DeletePersonalDataModel> _logger;

        private readonly ApplicationDbContext _dbContext;

        public DeletePersonalDataModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<DeletePersonalDataModel> logger,
            ApplicationDbContext dbContext)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _dbContext = dbContext;
        }

        [BindProperty]
        public InputModel Input { get; set; } =
            new InputModel();

        public bool RequirePassword { get; set; }

        public bool CanDeleteAccount { get; set; }

        public string? DeleteRestrictionMessage { get; set; }

        public class InputModel
        {
            [DataType(DataType.Password)]
            [Display(Name = "Настояща парола")]
            public string? Password { get; set; }

            [Display(Name =
                "Разбирам, че изтриването на профила е необратимо.")]
            public bool ConfirmDeletion { get; set; }
        }

        private async Task CheckDeleteRestrictionsAsync(
            ApplicationUser user)
        {
            CanDeleteAccount = false;

            DeleteRestrictionMessage = null;

            RequirePassword =
                await _userManager.HasPasswordAsync(user);

            if (await _userManager.IsInRoleAsync(
                    user,
                    RoleConstants.Administrator))
            {
                DeleteRestrictionMessage =
                    "Административните профили са защитени " +
                    "и не могат да бъдат изтрити от тази страница.";

                return;
            }

            bool hasEvents =
                await _dbContext.Events.AnyAsync(
                    e => e.OrganizerId == user.Id);

            if (hasEvents)
            {
                DeleteRestrictionMessage =
                    "Вашият профил има създадени събития. " +
                    "Свържете се с администратор.";

                return;
            }

            bool hasReservations =
                await _dbContext.Reservations.AnyAsync(
                    r => r.UserId == user.Id);

            if (hasReservations)
            {
                DeleteRestrictionMessage =
                    "Вашият профил има история на резервации. " +
                    "Свържете се с администратор.";

                return;
            }

            bool hasReviews =
                await _dbContext.Reviews.AnyAsync(
                    r => r.UserId == user.Id);

            if (hasReviews)
            {
                DeleteRestrictionMessage =
                    "Вашият профил има публикувани отзиви. " +
                    "Свържете се с администратор.";

                return;
            }

            if (!RequirePassword)
            {
                DeleteRestrictionMessage =
                    "За автоматично изтриване е необходимо " +
                    "профилът да има зададена парола.";

                return;
            }

            CanDeleteAccount = true;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            await CheckDeleteRestrictionsAsync(user);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            await CheckDeleteRestrictionsAsync(user);

            if (!CanDeleteAccount)
            {
                return Page();
            }

            if (!Input.ConfirmDeletion)
            {
                ModelState.AddModelError(
                    "Input.ConfirmDeletion",
                    "Трябва да потвърдите изтриването на профила.");
            }

            if (RequirePassword &&
                string.IsNullOrEmpty(Input.Password))
            {
                ModelState.AddModelError(
                    "Input.Password",
                    "Въведете настоящата си парола.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (RequirePassword &&
                !await _userManager.CheckPasswordAsync(
                    user,
                    Input.Password!))
            {
                ModelState.AddModelError(
                    "Input.Password",
                    "Въведената парола е неправилна.");

                return Page();
            }

            string userId =
                await _userManager.GetUserIdAsync(user);

            try
            {
                var result =
                    await _userManager.DeleteAsync(user);

                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    return Page();
                }
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Unable to delete user {UserId}.",
                    userId);

                ModelState.AddModelError(
                    string.Empty,
                    "Профилът не може да бъде изтрит. " +
                    "Възможно е да има свързани записи в системата.");

                return Page();
            }

            await _signInManager.SignOutAsync();

            _logger.LogInformation(
                "User with ID {UserId} deleted their account.",
                userId);

            return LocalRedirect("~/");
        }
    }
}
