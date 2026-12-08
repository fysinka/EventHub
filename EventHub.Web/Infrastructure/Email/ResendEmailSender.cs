using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EventHub.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace EventHub.Web.Infrastructure.Email;

public sealed class ResendEmailSender(
    HttpClient client,
    IOptions<EmailSettings> options,
    EmailSubmissionLimit limit,
    ILogger<ResendEmailSender> logger) : IEmailSender<ApplicationUser>
{
    public bool Available => options.Value.Enabled && options.Value.IsConfigured;

    public async Task<EmailSubmission> SendAsync(
        IdentityEmailRequest message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return EmailSubmission.Disabled;
        }

        if (!settings.IsConfigured)
        {
            logger.LogWarning("EventHub email is enabled but its configuration is incomplete or invalid.");
            return EmailSubmission.Unavailable;
        }

        if (!MailAddress.TryCreate(message.Recipient, out var recipient)
            || !recipient.Address.Equals(message.Recipient.Trim(), StringComparison.OrdinalIgnoreCase)
            || recipient.Host.TrimEnd('.').Equals("eventhub.example", StringComparison.OrdinalIgnoreCase)
            || recipient.Host.TrimEnd('.').EndsWith(".eventhub.example", StringComparison.OrdinalIgnoreCase))
        {
            return EmailSubmission.Suppressed;
        }

        var origin = settings.Origin!;
        if (!Uri.TryCreate(origin, message.Link, out var link)
            || string.IsNullOrWhiteSpace(message.Link)
            || link.Scheme != origin.Scheme || link.Authority != origin.Authority
            || link.UserInfo.Length != 0 || !link.AbsolutePath.StartsWith("/Identity/Account/", StringComparison.OrdinalIgnoreCase))
        {
            return EmailSubmission.Unavailable;
        }

        if (!limit.TryAcquire(recipient.Address, message.Kind))
        {
            return EmailSubmission.Limited;
        }

        var (subject, html, text) = IdentityEmailTemplate.Render(message.Kind, link);
        using var request = new HttpRequestMessage(HttpMethod.Post, "emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        var fingerprint = SHA256.HashData(Encoding.UTF8.GetBytes($"{settings.From}\n{recipient.Address}\n{subject}\n{link.AbsoluteUri}"));
        request.Headers.Add("Idempotency-Key", $"eventhub-{Convert.ToHexString(fingerprint)}");
        request.Content = JsonContent.Create(new { from = settings.From, to = new[] { recipient.Address }, subject, html, text });

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Resend rejected an EventHub email submission with HTTP {StatusCode}.", (int)response.StatusCode);
                return EmailSubmission.Failed;
            }

            using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (payload.RootElement.ValueKind == JsonValueKind.Object
                && payload.RootElement.TryGetProperty("id", out var id)
                && id.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(id.GetString()))
            {
                return EmailSubmission.Accepted;
            }

            logger.LogWarning("Resend returned no submission identifier for an EventHub email.");
            return EmailSubmission.Failed;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The EventHub email submission to Resend timed out.");
            return EmailSubmission.Failed;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or IOException)
        {
            logger.LogWarning("The EventHub email submission to Resend failed at the transport or response boundary.");
            return EmailSubmission.Failed;
        }
    }

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        SendAsync(new(email, IdentityEmailKind.ConfirmEmail, WebUtility.HtmlDecode(confirmationLink)));

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        SendAsync(new(email, IdentityEmailKind.PasswordReset, WebUtility.HtmlDecode(resetLink)));

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        throw new NotSupportedException("EventHub uses Identity password reset links.");
}
