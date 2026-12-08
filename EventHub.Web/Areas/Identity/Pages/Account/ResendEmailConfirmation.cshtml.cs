// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using EventHub.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace EventHub.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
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
    private readonly Microsoft.AspNetCore.Identity.UI.Services.IEmailSender _emailSender;

    public ResendEmailConfirmationModel(UserManager<ApplicationUser> userManager, Microsoft.AspNetCore.Identity.UI.Services.IEmailSender emailSender)
    {
        _userManager = userManager;
        _emailSender = emailSender;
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

        var user = await _userManager.FindByEmailAsync(Input.Email);
        if (user == null)
        {
            StatusMessage = "Ако има профил с този адрес и е необходима проверка, ще получите инструкции по имейл.";
            return Page();
        }

        var userId = await _userManager.GetUserIdAsync(user);
        var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = Url.Page(
            "/Account/ConfirmEmail",
            pageHandler: null,
            values: new { userId = userId, code = code },
            protocol: Request.Scheme)!;
        if (callbackUrl is not null)
        {
            await _emailSender.SendEmailAsync(Input.Email, "Потвърждение на имейл – EventHub",
                $"За да потвърдите имейл адреса си, <a href=\"{HtmlEncoder.Default.Encode(callbackUrl)}\">отворете тази връзка</a>.");
        }

        StatusMessage = "Ако има профил с този адрес и е необходима проверка, ще получите инструкции по имейл.";
        return Page();
    }
}
