
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

using EventHub.Data.Models;

namespace EventHub.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class TwoFactorAuthenticationModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly SignInManager<ApplicationUser> _signInManager;

        private readonly ILogger<TwoFactorAuthenticationModel> _logger;

        public TwoFactorAuthenticationModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<TwoFactorAuthenticationModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        public bool HasAuthenticator { get; set; }

        public int RecoveryCodesLeft { get; set; }

        public bool Is2faEnabled { get; set; }

        public bool IsMachineRemembered { get; set; }

        [TempData]
        public string? StatusMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            HasAuthenticator =
                await _userManager
                    .GetAuthenticatorKeyAsync(user) != null;

            Is2faEnabled =
                await _userManager
                    .GetTwoFactorEnabledAsync(user);

            IsMachineRemembered =
                await _signInManager
                    .IsTwoFactorClientRememberedAsync(user);

            RecoveryCodesLeft =
                await _userManager
                    .CountRecoveryCodesAsync(user);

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

            await _signInManager
                .ForgetTwoFactorClientAsync();

            _logger.LogInformation(
                "User {UserId} removed a remembered two-factor browser.",
                user.Id);

            StatusMessage =
                "Този браузър вече не е запомнен. " +
                "При следващо влизане от него ще бъде " +
                "поискан код за двуфакторна защита, " +
                "ако защитата е активирана.";

            return RedirectToPage();
        }
    }
}
