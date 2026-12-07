
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

using EventHub.Data.Models;

namespace EventHub.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class ChangePasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly SignInManager<ApplicationUser> _signInManager;

        private readonly ILogger<ChangePasswordModel> _logger;

        public ChangePasswordModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<ChangePasswordModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } =
            new InputModel();

        [TempData]
        public string? StatusMessage { get; set; }

        public class InputModel
        {
            [Required(
                ErrorMessage = "Настоящата парола е задължителна.")]
            [DataType(DataType.Password)]
            [Display(Name = "Настояща парола")]
            public string OldPassword { get; set; } =
                string.Empty;

            [Required(
                ErrorMessage = "Новата парола е задължителна.")]
            [StringLength(
                100,
                MinimumLength = 8,
                ErrorMessage = "Паролата трябва да съдържа между {2} и {1} символа.")]
            [DataType(DataType.Password)]
            [Display(Name = "Нова парола")]
            public string NewPassword { get; set; } =
                string.Empty;

            [Required(
                ErrorMessage = "Потвърждението на паролата е задължително.")]
            [DataType(DataType.Password)]
            [Display(Name = "Потвърдете новата парола")]
            [Compare(
                nameof(NewPassword),
                ErrorMessage = "Новата парола и потвърждението не съвпадат.")]
            public string ConfirmPassword { get; set; } =
                string.Empty;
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

            var hasPassword =
                await _userManager.HasPasswordAsync(user);

            if (!hasPassword)
            {
                return RedirectToPage("./SetPassword");
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            var changePasswordResult =
                await _userManager.ChangePasswordAsync(
                    user,
                    Input.OldPassword,
                    Input.NewPassword);

            if (!changePasswordResult.Succeeded)
            {
                foreach (var error in changePasswordResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return Page();
            }

            await _signInManager.RefreshSignInAsync(user);

            _logger.LogInformation(
                "User changed their password successfully.");

            StatusMessage =
                "Паролата беше променена успешно.";

            return RedirectToPage();
        }
    }
}
