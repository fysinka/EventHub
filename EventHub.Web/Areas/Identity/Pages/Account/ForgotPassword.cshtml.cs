
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

using EventHub.Data.Models;

namespace EventHub.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly IEmailSender _emailSender;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender)
        {
            _userManager = userManager;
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
                },
                protocol: Request.Scheme);

            if (!string.IsNullOrWhiteSpace(callbackUrl))
            {
                await _emailSender.SendEmailAsync(
                    email,
                    "Възстановяване на парола – EventHub",
                    $"Получихме заявка за възстановяване " +
                    $"на паролата на вашия профил в EventHub. " +
                    $"<br><br>" +
                    $"За да зададете нова парола, " +
                    $"<a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>" +
                    $"натиснете тук</a>." +
                    $"<br><br>" +
                    $"Ако не сте изпращали тази заявка, " +
                    $"можете да пренебрегнете съобщението.");
            }

            return RedirectToPage(
                "./ForgotPasswordConfirmation");
        }
    }
}
