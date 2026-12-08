using System.Net.Mail;

namespace EventHub.Web.Infrastructure.Email;

public sealed class EmailSettings
{
    public bool Enabled { get; set; }
    public string Provider { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "";
    public string? ApiKey { get; set; }

    internal Uri? Origin =>
        Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0
        && uri.PathAndQuery == "/" && uri.Fragment.Length == 0
        ? uri : null;

    internal string? From =>
        FromName.Length <= 100 && !FromName.Any(char.IsControl)
        && MailAddress.TryCreate(FromAddress, out var address)
        && address.Address.Equals(FromAddress.Trim(), StringComparison.OrdinalIgnoreCase)
        ? new MailAddress(address.Address, FromName).ToString() : null;

    internal bool IsConfigured =>
        Provider.Equals("Resend", StringComparison.OrdinalIgnoreCase)
        && From is not null && Origin is not null
        && !string.IsNullOrWhiteSpace(ApiKey) && ApiKey.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
}

public enum IdentityEmailKind { PasswordReset, ConfirmEmail, ChangeEmail }

public enum EmailSubmission { Accepted, Disabled, Unavailable, Suppressed, Limited, Failed }

public sealed record IdentityEmailRequest(string Recipient, IdentityEmailKind Kind, string? Link);
