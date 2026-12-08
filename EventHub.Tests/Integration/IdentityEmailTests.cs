using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Tests.Infrastructure;
using EventHub.Web.Infrastructure.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventHub.Tests.Integration;

public sealed class IdentityEmailTests : SqlServerTest
{
    private const string Email = "reader@eventhub.invalid";
    private const string OldPassword = "OldSecure8!";
    private const string NewPassword = "NewSecure9!";
    private const string Account = "/Identity/Account/";

    [Fact]
    public async Task PasswordResetIsGenericAndLinkWorksOnlyOnce()
    {
        using var handler = new ResendCapture();
        using var app = Application(handler);
        await ConfigureUser(app, confirmed: true);
        using var client = app.CreateBrowserClient();

        var missing = await Post(client, Account + "ForgotPassword", new() { ["Input.Email"] = "missing@example.net" });
        var known = await Post(client, Account + "ForgotPassword", new() { ["Input.Email"] = Email });
        Assert.Equal(HttpStatusCode.Redirect, known.StatusCode);
        Assert.Equal(missing.StatusCode, known.StatusCode);
        Assert.Equal(missing.Headers.Location, known.Headers.Location);

        var link = await handler.NextLink();
        Assert.Equal("public.eventhub.test", link.Host);
        Assert.Equal(Account + "ResetPassword", link.AbsolutePath);
        var code = QueryHelpers.ParseQuery(link.Query)["code"].ToString();
        Assert.NotEmpty(code);
        var applied = await Post(client, link.PathAndQuery, ResetForm(code, NewPassword));
        Assert.Equal(HttpStatusCode.Redirect, applied.StatusCode);
        Assert.EndsWith("ResetPasswordConfirmation", applied.Headers.Location!.OriginalString);

        var replay = await Post(client, link.PathAndQuery, ResetForm(code, OldPassword));
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Contains("невалиден или е изтекъл", await Read(replay));

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await users.FindByEmailAsync(Email))!;
        Assert.True(await users.CheckPasswordAsync(user, NewPassword));
        Assert.False(await users.CheckPasswordAsync(user, OldPassword));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidOrExpiredResetTokensKeepOriginalPassword(bool expired)
    {
        using var handler = new ResendCapture();
        using var app = Application(handler, expired);
        await ConfigureUser(app, confirmed: true);
        using var client = app.CreateBrowserClient();
        var passwordReset = Account + "ResetPassword";
        string token;
        if (expired)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            token = await users.GeneratePasswordResetTokenAsync((await users.FindByEmailAsync(Email))!);
        }
        else
        {
            token = "invalid-test-token";
        }

        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var response = await Post(client, $"{passwordReset}?code={encoded}", ResetForm(encoded, NewPassword));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("невалиден или е изтекъл", await Read(response));

        await using var checkScope = app.Services.CreateAsyncScope();
        var check = checkScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True(await check.CheckPasswordAsync((await check.FindByEmailAsync(Email))!, OldPassword));
    }

    [Fact]
    public async Task ResendConfirmationAndEmailChangeUseIdentityLinks()
    {
        using var handler = new ResendCapture();
        using var app = Application(handler);
        await ConfigureUser(app, confirmed: false);
        using var client = app.CreateBrowserClient();
        var acknowledgement = await Post(client, Account + "ResendEmailConfirmation",
            new() { ["Input.Email"] = Email });
        Assert.Equal(HttpStatusCode.OK, acknowledgement.StatusCode);
        var confirmation = await handler.NextLink();
        Assert.Equal(Account + "ConfirmEmail", confirmation.AbsolutePath);
        var confirmed = await client.GetAsync(confirmation.PathAndQuery, Cancellation);
        Assert.Contains("Имейл адресът е потвърден", await Read(confirmed));

        var login = await Post(client, Account + "Login",
            new() { ["Input.Email"] = Email, ["Input.Password"] = OldPassword });
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        const string replacement = "replacement@eventhub.invalid";
        var changeRequest = await Post(client, Account + "Manage/Email?handler=ChangeEmail", new() { ["Input.NewEmail"] = replacement });
        Assert.Equal(HttpStatusCode.Redirect, changeRequest.StatusCode);
        using var status = await client.GetAsync(Account + "Manage/Email", Cancellation);
        Assert.Contains("Resend прие заявката за изпращане", await Read(status));

        var change = await handler.NextLink();
        Assert.Equal(Account + "ConfirmEmailChange", change.AbsolutePath);
        using var changed = await client.GetAsync(change.PathAndQuery, Cancellation);
        Assert.Contains("Новият имейл адрес е потвърден", await Read(changed));

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = Assert.IsType<ApplicationUser>(await users.FindByEmailAsync(replacement));
        Assert.Equal(replacement, user.UserName);
        Assert.True(user.EmailConfirmed);
    }

    [Fact]
    public async Task RepeatedAnonymousSubmissionsAreRateLimited()
    {
        using var handler = new ResendCapture();
        using var app = Application(handler);
        using var client = app.CreateBrowserClient();
        for (var attempt = 0; attempt < 8; attempt++)
        {
            using var response = await Post(client, Account + "ForgotPassword",
                new() { ["Input.Email"] = "missing@example.net" });
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        using var limited = await Post(client, Account + "ForgotPassword",
            new() { ["Input.Email"] = "missing@example.net" });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("Твърде много заявки", await Read(limited));
    }

    private ErrorTestApplication Application(ResendCapture handler, bool expired = false) =>
        new(Db.Database.GetConnectionString()!, configureServices: services =>
        {
            services.PostConfigure<EmailSettings>(settings =>
            {
                settings.Enabled = true;
                settings.Provider = "Resend";
                settings.ApiKey = "integration-test-placeholder";
                settings.FromAddress = "mail@example.org";
                settings.FromName = "EventHub";
                settings.PublicBaseUrl = "https://public.eventhub.test";
            });
            services.AddHttpClient<ResendEmailSender>().ConfigurePrimaryHttpMessageHandler(() => handler);
            if (expired)
            {
                services.Configure<DataProtectionTokenProviderOptions>(options =>
                    options.TokenLifespan = TimeSpan.FromSeconds(-1));
            }
        });

    private static async Task ConfigureUser(ErrorTestApplication app, bool confirmed)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await users.FindByEmailAsync(Email))!;
        user.EmailConfirmed = confirmed;
        Assert.True((await users.UpdateAsync(user)).Succeeded);
        Assert.True((await users.AddPasswordAsync(user, OldPassword)).Succeeded);
    }

    private static Dictionary<string, string> ResetForm(string code, string password) => new()
    {
        ["Input.Email"] = Email,
        ["Input.Code"] = code,
        ["Input.Password"] = password,
        ["Input.ConfirmPassword"] = password
    };

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path, Dictionary<string, string> fields)
    {
        using var page = await client.GetAsync(path, Cancellation);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var token = Regex.Match(await Read(page), "name=\"__RequestVerificationToken\"[^>]+value=\"([^\"]+)\"");
        Assert.True(token.Success, "Razor form is missing its antiforgery token.");
        fields.Add("__RequestVerificationToken", token.Groups[1].Value);
        using var form = new FormUrlEncodedContent(fields);
        return await client.PostAsync(path, form, Cancellation);
    }

    private static async Task<string> Read(HttpResponseMessage message) =>
        WebUtility.HtmlDecode(await message.Content.ReadAsStringAsync(Cancellation));

    private sealed class ResendCapture : HttpMessageHandler
    {
        private readonly Channel<Uri> links = Channel.CreateUnbounded<Uri>();

        public async Task<Uri> NextLink()
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            return await links.Reader.ReadAsync(timeout.Token);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            var text = json.RootElement.GetProperty("text").GetString()!;
            var link = Regex.Match(text, @"https://[^\s]+").Value;
            await links.Writer.WriteAsync(new Uri(link), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"id":"mock"}""") };
        }
    }
}
