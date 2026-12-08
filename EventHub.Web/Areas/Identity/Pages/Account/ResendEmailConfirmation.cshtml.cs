// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;
using System.Text;
using EventHub.Web.Infrastructure.Email;
using EventHub.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;

namespace EventHub.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
[EnableRateLimiting("identity-email")]
public class ResendEmailConfirmationModel : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {

        [Required(ErrorMessage = "Имейл адресът е задължителен.")]
        [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес.")]
        [Display(Name = "Имейл адрес")]
        public string Email { get; set; } = default!;
    }

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IdentityEmailQueue _emailQueue;
    private readonly ResendEmailSender _emailSender;

    public ResendEmailConfirmationModel(UserManager<ApplicationUser> userManager, ResendEmailSender emailSender, IdentityEmailQueue emailQueue)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _emailQueue = emailQueue;
    }

    public void OnGet()
    {
    }

    public string? StatusMessage { get; private set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!_emailSender.Available)
        {
            StatusMessage = "Изпращането на имейли в момента не е достъпно.";
            return Page();
        }

        const string acknowledgement = "Ако адресът е свързан с непотвърден профил, може да получите инструкции за потвърждение.";
        var email = Input.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || await _userManager.IsEmailConfirmedAsync(user))
        {
            StatusMessage = acknowledgement;
            return Page();
        }

        var userId = await _userManager.GetUserIdAsync(user);
        var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = Url.Page(
            "/Account/ConfirmEmail",
            pageHandler: null,
            values: new { userId = userId, code = code })!;
        _emailQueue.Enqueue(new(email, IdentityEmailKind.ConfirmEmail, callbackUrl));

        StatusMessage = acknowledgement;
        return Page();
    }
}
