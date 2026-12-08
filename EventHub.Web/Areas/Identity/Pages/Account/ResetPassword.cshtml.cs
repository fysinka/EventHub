
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;
using System.Text;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

using EventHub.Data.Models;

namespace EventHub.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ResetPasswordModel(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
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

            [Required(
                ErrorMessage = "Новата парола е задължителна.")]
            [StringLength(
                100,
                MinimumLength = 8,
                ErrorMessage = "Паролата трябва да съдържа между {2} и {1} символа.")]
            [DataType(DataType.Password)]
            [Display(Name = "Нова парола")]
            public string Password { get; set; } =
                string.Empty;

            [Required(
                ErrorMessage = "Потвърждението на паролата е задължително.")]
            [DataType(DataType.Password)]
            [Display(Name = "Потвърдете новата парола")]
            [Compare(
                nameof(Password),
                ErrorMessage = "Паролата и потвърждението не съвпадат.")]
            public string ConfirmPassword { get; set; } =
                string.Empty;

            [Required(
                ErrorMessage = "Липсва код за възстановяване на паролата.")]
            public string Code { get; set; } =
                string.Empty;
        }

        public IActionResult OnGet(string? code = null)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return BadRequest(
                    "Липсва код за възстановяване на паролата.");
            }

            if (!TryDecodeCode(code, out _))
            {
                return BadRequest("Връзката за възстановяване на паролата е невалидна.");
            }

            Input = new InputModel { Code = code };

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (!TryDecodeCode(Input.Code, out var decodedCode))
            {
                ModelState.AddModelError(string.Empty, "Връзката за възстановяване е невалидна или е изтекла.");
                return Page();
            }

            var user =
                await _userManager.FindByEmailAsync(
                    Input.Email.Trim());

            if (user == null ||
                !await _userManager.IsEmailConfirmedAsync(user))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Линкът за възстановяване е невалиден или е изтекъл.");

                return Page();
            }

            var result =
                await _userManager.ResetPasswordAsync(
                    user,
                    decodedCode,
                    Input.Password);

            if (result.Succeeded)
            {
                return RedirectToPage(
                    "./ResetPasswordConfirmation");
            }

            if (result.Errors.Any(
                    e => e.Code == "InvalidToken"))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Линкът за възстановяване е невалиден или е изтекъл.");

                return Page();
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return Page();
        }

        private static bool TryDecodeCode(string code, out string decoded)
        {
            decoded = string.Empty;
            if (code.Length > 4096)
            {
                return false;
            }

            try
            {
                decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
                return decoded.Length != 0;
            }
            catch (Exception exception) when (exception is FormatException or ArgumentException)
            {
                return false;
            }
        }
    }
}
