
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;
using System.Text;
using EventHub.Web.Infrastructure.Email;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;

using EventHub.Data.Models;

namespace EventHub.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [EnableRateLimiting("identity-email")]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly IdentityEmailQueue _emailQueue;
        private readonly ResendEmailSender _emailSender;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IdentityEmailQueue emailQueue,
            ResendEmailSender emailSender)
        {
            _userManager = userManager;
            _emailQueue = emailQueue;
            _emailSender = emailSender;
        }

        [BindProperty]
        public InputModel Input { get; set; } =
            new InputModel();

        public class InputModel
        {
            [Required(
                ErrorMessage = "Имейл адресът е задължителен.")]
            [EmailAddress(
                ErrorMessage = "Въведете валиден имейл адрес.")]
            [StringLength(
                256,
                ErrorMessage = "Имейл адресът е прекалено дълъг.")]
            [Display(Name = "Имейл адрес")]
            public string Email { get; set; } =
                string.Empty;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (!_emailSender.Available)
            {
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            string email = Input.Email.Trim();

            var user =
                await _userManager.FindByEmailAsync(email);

            if (user == null ||
                !await _userManager.IsEmailConfirmedAsync(user))
            {
                return RedirectToPage(
                    "./ForgotPasswordConfirmation");
            }

            var code =
                await _userManager
                    .GeneratePasswordResetTokenAsync(user);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));

            var callbackUrl = Url.Page(
                "/Account/ResetPassword",
                pageHandler: null,
                values: new
                {
                    area = "Identity",
                    code
                });

            _emailQueue.Enqueue(new(email, IdentityEmailKind.PasswordReset, callbackUrl));

            return RedirectToPage(
                "./ForgotPasswordConfirmation");
        }
    }
}
