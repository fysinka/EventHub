
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

using EventHub.Common.Constants;
using EventHub.Data;
using EventHub.Data.Models;

using static EventHub.Common.Constants
    .EntityValidationConstants.ApplicationUser;

namespace EventHub.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly ApplicationDbContext _dbContext;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            ApplicationDbContext dbContext)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _dbContext = dbContext;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string ReturnUrl { get; set; } = string.Empty;

        public IList<AuthenticationScheme> ExternalLogins
        {
            get;
            set;
        } = new List<AuthenticationScheme>();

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

            [Required(ErrorMessage = "Имейл адресът е задължителен.")]
            [EmailAddress(
                ErrorMessage = "Въведете валиден имейл адрес.")]
            [Display(Name = "Имейл адрес")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Паролата е задължителна.")]
            [StringLength(
                100,
                MinimumLength = 8,
                ErrorMessage = "Паролата трябва да съдържа между {2} и {1} символа.")]
            [DataType(DataType.Password)]
            [Display(Name = "Парола")]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Потвърдете паролата.")]
            [DataType(DataType.Password)]
            [Display(Name = "Потвърди паролата")]
            [Compare(
                nameof(Password),
                ErrorMessage = "Въведените пароли не съвпадат.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = Url.IsLocalUrl(returnUrl)
                ? returnUrl!
                : Url.Content("~/");

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync())
                .ToList();
        }

        public async Task<IActionResult> OnPostAsync(
            string? returnUrl = null)
        {
            ReturnUrl = Url.IsLocalUrl(returnUrl)
                ? returnUrl!
                : Url.Content("~/");

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync())
                .ToList();

            Input.FirstName = Input.FirstName?.Trim()
                ?? string.Empty;

            Input.LastName = Input.LastName?.Trim()
                ?? string.Empty;

            Input.Email = Input.Email?.Trim()
                ?? string.Empty;

            if (Input.FirstName.Length < FirstNameMinLength)
            {
                ModelState.AddModelError(
                    "Input.FirstName",
                    "Моля, въведете валидно име.");
            }

            if (Input.LastName.Length < LastNameMinLength)
            {
                ModelState.AddModelError(
                    "Input.LastName",
                    "Моля, въведете валидна фамилия.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = new ApplicationUser
            {
                FirstName = Input.FirstName,
                LastName = Input.LastName,
                UserName = Input.Email,
                Email = Input.Email,
                RegisteredOn = DateTime.UtcNow
            };

            // Create the user and assign the default role
            // within a single database transaction.
            await using (var transaction =
                await _dbContext.Database.BeginTransactionAsync())
            {
                var result = await _userManager
                    .CreateAsync(user, Input.Password);

                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    await transaction.RollbackAsync();

                    return Page();
                }

                var roleResult = await _userManager
                    .AddToRoleAsync(user, RoleConstants.User);

                if (!roleResult.Succeeded)
                {
                    _logger.LogError(
                        "Failed to assign default role: {Errors}",
                        string.Join(", ", roleResult.Errors
                            .Select(e => e.Description)));

                    await transaction.RollbackAsync();

                    ModelState.AddModelError(
                        string.Empty,
                        "Регистрацията не можа да бъде завършена. Моля, опитайте отново.");

                    return Page();
                }

                await transaction.CommitAsync();
            }

            _logger.LogInformation(
                "A new EventHub user account was created.");

            // Email confirmation, when enabled.
            if (_userManager.Options.SignIn.RequireConfirmedAccount)
            {
                var userId = await _userManager
                    .GetUserIdAsync(user);

                var code = await _userManager
                    .GenerateEmailConfirmationTokenAsync(user);

                code = WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(code));

                var callbackUrl = Url.Page(
                    "/Account/ConfirmEmail",
                    pageHandler: null,
                    values: new
                    {
                        area = "Identity",
                        userId,
                        code,
                        returnUrl = ReturnUrl
                    },
                    protocol: Request.Scheme);

                await _emailSender.SendEmailAsync(
                    Input.Email,
                    "Потвърдете своя имейл адрес – EventHub",
                    "Благодарим ви, че се регистрирахте в EventHub! " +
                    "За да потвърдите своя профил, " +
                    $"<a href='{HtmlEncoder.Default.Encode(callbackUrl!)}'>" +
                    "натиснете тук</a>.");

                return RedirectToPage(
                    "RegisterConfirmation",
                    new
                    {
                        email = Input.Email,
                        returnUrl = ReturnUrl
                    });
            }

            await _signInManager.SignInAsync(
                user,
                isPersistent: false);

            return LocalRedirect(ReturnUrl);
        }
    }
}
