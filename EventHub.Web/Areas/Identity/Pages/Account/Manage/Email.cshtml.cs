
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


namespace EventHub.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class EmailModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly SignInManager<ApplicationUser> _signInManager;

        private readonly IEmailSender _emailSender;

        public EmailModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailSender emailSender)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
        }

        [Display(Name = "Настоящ имейл адрес")]
        public string Email { get; set; } = string.Empty;

        public bool IsEmailConfirmed { get; set; }

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } =
            new InputModel();

        public class InputModel
        {
            [Required(
                ErrorMessage = "Новият имейл адрес е задължителен.")]
            [EmailAddress(
                ErrorMessage = "Въведете валиден имейл адрес.")]
            [StringLength(
                256,
                ErrorMessage = "Имейл адресът е прекалено дълъг.")]
            [Display(Name = "Нов имейл адрес")]
            public string NewEmail { get; set; } =
                string.Empty;
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            Email =
                await _userManager.GetEmailAsync(user)
                ?? string.Empty;

            Input = new InputModel
            {
                NewEmail = Email
            };

            IsEmailConfirmed =
                await _userManager.IsEmailConfirmedAsync(user);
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

            await LoadAsync(user);

            return Page();
        }

        public async Task<IActionResult> OnPostChangeEmailAsync()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            Email =
                await _userManager.GetEmailAsync(user)
                ?? string.Empty;

            IsEmailConfirmed =
                await _userManager.IsEmailConfirmedAsync(user);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            string newEmail = Input.NewEmail.Trim();

            if (string.Equals(
                    newEmail,
                    Email,
                    StringComparison.OrdinalIgnoreCase))
            {
                StatusMessage =
                    "Имейл адресът остава непроменен.";

                return RedirectToPage();
            }

            var existingUser =
                await _userManager.FindByEmailAsync(newEmail);

            if (existingUser != null &&
                existingUser.Id != user.Id)
            {
                ModelState.AddModelError(
                    "Input.NewEmail",
                    "Този имейл адрес не може да бъде използван.");

                return Page();
            }

            var userId =
                await _userManager.GetUserIdAsync(user);

            var code =
                await _userManager.GenerateChangeEmailTokenAsync(
                    user,
                    newEmail);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));

            var callbackUrl = Url.Page(
                "/Account/ConfirmEmailChange",
                pageHandler: null,
                values: new
                {
                    area = "Identity",
                    userId = userId,
                    email = newEmail,
                    code = code
                },
                protocol: Request.Scheme);

            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Линкът за потвърждение не можа да бъде създаден.");

                return Page();
            }

            await _emailSender.SendEmailAsync(
                newEmail,
                "Потвърждение на нов имейл – EventHub",
                $"За да потвърдите новия си имейл адрес, " +
                $"<a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>" +
                $"натиснете тук</a>.");

            StatusMessage =
                "Заявката за промяна на имейла е обработена. " +
                "Проверете новата си електронна поща за линк за потвърждение.";

            return RedirectToPage();
        }

        public async Task<IActionResult>
            OnPostSendVerificationEmailAsync()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            if (await _userManager.IsEmailConfirmedAsync(user))
            {
                StatusMessage =
                    "Имейл адресът вече е потвърден.";

                return RedirectToPage();
            }

            var email =
                await _userManager.GetEmailAsync(user);

            if (string.IsNullOrWhiteSpace(email))
            {
                StatusMessage =
                    "Грешка. Профилът няма регистриран имейл адрес.";

                return RedirectToPage();
            }

            var userId =
                await _userManager.GetUserIdAsync(user);

            var code =
                await _userManager
                    .GenerateEmailConfirmationTokenAsync(user);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));

            var callbackUrl = Url.Page(
                "/Account/ConfirmEmail",
                pageHandler: null,
                values: new
                {
                    area = "Identity",
                    userId = userId,
                    code = code
                },
                protocol: Request.Scheme);

            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                StatusMessage =
                    "Грешка. Връзката за потвърждение не можа да бъде създаден.";

                return RedirectToPage();
            }

            await _emailSender.SendEmailAsync(
                email,
                "Потвърждение на имейл – EventHub",
                $"За да потвърдите имейл адреса си, " +
                $"<a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>" +
                $"натиснете тук</a>.");

            StatusMessage =
                "Заявката за потвърждение е обработена. " +
                "Проверете електронната си поща.";

            return RedirectToPage();
        }
    }
}
