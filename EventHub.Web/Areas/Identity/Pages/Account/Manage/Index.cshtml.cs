
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using EventHub.Data.Models;

using static EventHub.Common.Constants
    .EntityValidationConstants.ApplicationUser;

namespace EventHub.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly SignInManager<ApplicationUser> _signInManager;

        public IndexModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [Display(Name = "Потребителско име")]
        public string Username { get; set; } = string.Empty;

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public class InputModel
        {
            [Required(ErrorMessage = "Името е задължително.")]
            [StringLength(
                FirstNameMaxLength,
                MinimumLength = FirstNameMinLength,
                ErrorMessage = "Името трябва да съдържа между {2} и {1} символа.")]
            [Display(Name = "Име")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Фамилията е задължителна.")]
            [StringLength(
                LastNameMaxLength,
                MinimumLength = LastNameMinLength,
                ErrorMessage = "Фамилията трябва да съдържа между {2} и {1} символа.")]
            [Display(Name = "Фамилия")]
            public string LastName { get; set; } = string.Empty;

            [Phone(ErrorMessage = "Въведете валиден телефонен номер.")]
            [Display(Name = "Телефонен номер")]
            public string? PhoneNumber { get; set; }
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            Username =
                await _userManager.GetUserNameAsync(user)
                ?? string.Empty;

            Input = new InputModel
            {
                FirstName = user.FirstName,

                LastName = user.LastName,

                PhoneNumber =
                    await _userManager.GetPhoneNumberAsync(user)
            };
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

        public async Task<IActionResult> OnPostAsync()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    "Потребителският профил не беше намерен.");
            }

            Username =
                await _userManager.GetUserNameAsync(user)
                ?? string.Empty;

            if (!ModelState.IsValid)
            {
                return Page();
            }

            string firstName = Input.FirstName.Trim();

            string lastName = Input.LastName.Trim();

            string? phoneNumber =
                string.IsNullOrWhiteSpace(Input.PhoneNumber)
                ? null
                : Input.PhoneNumber.Trim();

            if (firstName.Length < FirstNameMinLength)
            {
                ModelState.AddModelError(
                    "Input.FirstName",
                    $"Името трябва да съдържа поне {FirstNameMinLength} символа.");
            }

            if (lastName.Length < LastNameMinLength)
            {
                ModelState.AddModelError(
                    "Input.LastName",
                    $"Фамилията трябва да съдържа поне {LastNameMinLength} символа.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            user.FirstName = firstName;

            user.LastName = lastName;

            if (user.PhoneNumber != phoneNumber)
            {
                user.PhoneNumber = phoneNumber;

                user.PhoneNumberConfirmed = false;
            }

            var result =
                await _userManager.UpdateAsync(user);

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

            await _signInManager.RefreshSignInAsync(user);

            StatusMessage =
                "Промените в профила бяха запазени успешно.";

            return RedirectToPage();
        }
    }
}
