using System.Net;
using System.Text.Json;
using EventHub.Web.Infrastructure.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventHub.Tests.Unit;

public sealed class ResendEmailSenderTests
{
    [Theory]
    [InlineData(IdentityEmailKind.PasswordReset, "Възстановяване на парола")]
    [InlineData(IdentityEmailKind.ConfirmEmail, "Потвърждение на имейл")]
    [InlineData(IdentityEmailKind.ChangeEmail, "Потвърждение на нов имейл")]
    public async Task ResendReceivesLocalizedHtmlAndText(IdentityEmailKind kind, string title)
    {
        using var limit = new EmailSubmissionLimit();
        var handler = new StubHandler(async (message, cancellation) =>
        {
            Assert.Equal(HttpMethod.Post, message.Method);
            Assert.Equal("https://api.resend.com/emails", message.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer", message.Headers.Authorization!.Scheme);
            Assert.Equal(CreateSettings().ApiKey, message.Headers.Authorization.Parameter);
            Assert.StartsWith("eventhub-", Assert.Single(message.Headers.GetValues("Idempotency-Key")));
            using var json = JsonDocument.Parse(await message.Content!.ReadAsStringAsync(cancellation));
            var body = json.RootElement;
            Assert.Contains("mail@example.org", body.GetProperty("from").GetString());
            Assert.Equal("test@example.net", body.GetProperty("to")[0].GetString());
            Assert.Contains(title, body.GetProperty("subject").GetString());
            Assert.Contains("https://eventhub.test/Identity/Account/ResetPassword?code=a&amp;x=b",
                body.GetProperty("html").GetString());
            Assert.Contains("https://eventhub.test/Identity/Account/ResetPassword?code=a&x=b",
                body.GetProperty("text").GetString());
            return Result(HttpStatusCode.OK, """{"id":"test-id"}""");
        });
        using var client = CreateClient(handler);
        var sender = new ResendEmailSender(client, Options.Create(CreateSettings()), limit, new CaptureLogger());

        var request = new IdentityEmailRequest("test@example.net", kind, "/Identity/Account/ResetPassword?code=a&x=b");
        Assert.Equal(EmailSubmission.Accepted, await sender.SendAsync(request, TestContext.Current.CancellationToken));
        Assert.Equal(EmailSubmission.Limited, await sender.SendAsync(request, TestContext.Current.CancellationToken));
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData("disabled", EmailSubmission.Disabled)]
    [InlineData("missing-key", EmailSubmission.Unavailable)]
    [InlineData("wrong-origin", EmailSubmission.Unavailable)]
    [InlineData("demo-address", EmailSubmission.Suppressed)]
    public async Task BlockedSubmissionsNeverReachResend(string scenario, EmailSubmission expected)
    {
        using var limit = new EmailSubmissionLimit();
        var settings = CreateSettings();
        var request = new IdentityEmailRequest("test@example.net", IdentityEmailKind.ConfirmEmail,
            "/Identity/Account/ConfirmEmail?code=unused");
        switch (scenario)
        {
            case "disabled": settings.Enabled = false; break;
            case "missing-key": settings.ApiKey = null; break;
            case "wrong-origin": request = request with { Link = "https://different.example.net/Identity/Account/ConfirmEmail" }; break;
            case "demo-address": request = request with { Recipient = "demo.user01@EVENTHUB.EXAMPLE" }; break;
        }

        var handler = new StubHandler((_, _) => throw new InvalidOperationException("Unexpected HTTP request."));
        using var client = CreateClient(handler);
        var sender = new ResendEmailSender(client, Options.Create(settings), limit, new CaptureLogger());

        Assert.Equal(expected, await sender.SendAsync(request, TestContext.Current.CancellationToken));
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData("api-error")]
    [InlineData("network-error")]
    [InlineData("timeout")]
    [InlineData("bad-response")]
    [InlineData("no-id")]
    public async Task TransportFailuresAreSanitizedAndNeverRetried(string scenario)
    {
        const string privateMarker = "mock-sensitive-response-or-exception";
        var handler = new StubHandler(async (_, cancellation) =>
        {
            switch (scenario)
            {
                case "no-id": return Result(HttpStatusCode.OK, "{}");
                case "api-error": return Result(HttpStatusCode.TooManyRequests, privateMarker);
                case "network-error": throw new HttpRequestException(privateMarker);
                case "timeout": await Task.Delay(Timeout.InfiniteTimeSpan, cancellation); break;
            }

            return Result(HttpStatusCode.OK, privateMarker);
        });
        using var client = CreateClient(handler);
        client.Timeout = TimeSpan.FromMilliseconds(50);
        using var limit = new EmailSubmissionLimit();
        var logger = new CaptureLogger();
        var sender = new ResendEmailSender(client, Options.Create(CreateSettings()), limit, logger);
        var request = new IdentityEmailRequest("private@example.net", IdentityEmailKind.PasswordReset,
            "/Identity/Account/ResetPassword?code=private-token");

        Assert.Equal(EmailSubmission.Failed, await sender.SendAsync(request, TestContext.Current.CancellationToken));
        Assert.Equal(1, handler.Calls);
        var log = Assert.Single(logger.Events);
        Assert.DoesNotContain(privateMarker, log);
        Assert.DoesNotContain("private@example.net", log);
        Assert.DoesNotContain("private-token", log);
        Assert.DoesNotContain(CreateSettings().ApiKey!, log);
    }

    private static EmailSettings CreateSettings() => new()
    {
        Enabled = true,
        Provider = "Resend",
        ApiKey = "unit-test-placeholder",
        FromAddress = "mail@example.org",
        FromName = "EventHub",
        PublicBaseUrl = "https://eventhub.test"
    };

    private static HttpClient CreateClient(HttpMessageHandler handler) =>
        new(handler) { BaseAddress = new Uri("https://api.resend.com/") };

    private static HttpResponseMessage Result(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body) };

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return send(request, cancellationToken);
        }
    }

    private sealed class CaptureLogger : ILogger<ResendEmailSender>
    {
        public List<string> Events { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Assert.Null(exception);
            Events.Add(formatter(state, exception));
        }
    }
}
