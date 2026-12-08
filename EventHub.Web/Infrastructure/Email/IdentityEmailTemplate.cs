using System.Text.Encodings.Web;

namespace EventHub.Web.Infrastructure.Email;

internal static class IdentityEmailTemplate
{
    public static (string Subject, string Html, string Text) Render(IdentityEmailKind kind, Uri link)
    {
        var (title, description, action) = kind switch
        {
            IdentityEmailKind.PasswordReset => (
                "Възстановяване на парола",
                "Получихме заявка за задаване на нова парола за профила ви в EventHub.",
                "Задайте нова парола"),
            IdentityEmailKind.ChangeEmail => (
                "Потвърждение на нов имейл",
                "Получихме заявка този адрес да бъде свързан с профила ви в EventHub.",
                "Потвърдете новия адрес"),
            _ => (
                "Потвърждение на имейл",
                "Потвърдете, че този имейл адрес принадлежи на вас.",
                "Потвърдете адреса")
        };
        const string note = "Ако не сте подали тази заявка, можете да пренебрегнете съобщението.";
        var encoded = HtmlEncoder.Default.Encode(link.AbsoluteUri);
        var html = $"""
            <!doctype html>
            <html lang="bg">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title} – EventHub</title></head>
            <body style="margin:0;background:#f8fafc;color:#0f172a;font-family:Segoe UI,Arial,sans-serif">
              <table role="presentation" width="100%" style="border-collapse:collapse"><tr><td style="padding:24px 12px">
                <table role="presentation" align="center" width="100%" style="max-width:560px;background:#fff;border:1px solid #e2e8f0;border-radius:12px">
                  <tr><td style="padding:24px;line-height:1.55">
                    <p style="font-weight:600;margin:0 0 16px">EventHub</p>
                    <h1 style="font-size:24px;line-height:1.25;margin:0 0 12px">{title}</h1>
                    <p>{description}</p>
                    <p style="margin:24px 0"><a href="{encoded}" style="display:inline-block;background:#4f46e5;color:#fff;padding:12px 16px;border-radius:8px;text-decoration:none;font-weight:600">{action}</a></p>
                    <p style="color:#475569">{note}</p>
                  </td></tr>
                </table>
              </td></tr></table>
            </body>
            </html>
            """;
        return ($"{title} – EventHub", html,
            $"EventHub\n\n{title}\n\n{description}\n\n{action}: {link.AbsoluteUri}\n\n{note}");
    }
}
