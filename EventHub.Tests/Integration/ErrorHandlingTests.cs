using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using EventHub.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class ErrorHandlingTests : SqlServerTest
{
    [Theory]
    [InlineData("GET", "/nonexistent-eventhub-route")]
    [InlineData("POST", "/nonexistent-eventhub-route")]
    [InlineData("GET", "/Home/Error?statusCode=500&returnUrl=https://example.test/")]
    [InlineData("GET", "/Event/Details/2147483647")]
    public async Task Missing_routes_and_events_keep_http_404(string method, string path)
    {
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await client.SendAsync(request, Cancellation);

        var body = await AssertErrorAsync(response, HttpStatusCode.NotFound, "Страницата не е намерена");
        Assert.DoesNotContain("example.test", body);
        Assert.DoesNotContain("eh-error-reference", body);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Unhandled_exception_in_production_returns_500_without_diagnostics(string method)
    {
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), "/__tests/errors/exception");

        using var response = await client.SendAsync(request, Cancellation);

        var body = await AssertErrorAsync(response, HttpStatusCode.InternalServerError, "Вътрешна сървърна грешка");
        Assert.Contains("Идентификатор на заявката", body);
        Assert.Matches(@"<code>[^<]+</code>", body);
        Assert.DoesNotContain(ErrorTestController.DiagnosticMarker, body);
        Assert.DoesNotContain(nameof(InvalidOperationException), body);
        Assert.DoesNotContain("Stack trace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Integrated Security", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Development_can_still_return_the_developer_diagnostic_page()
    {
        await using var app = CreateApp(Environments.Development);
        using var client = app.CreateBrowserClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/__tests/errors/exception");
        request.Headers.Accept.ParseAdd("text/plain");

        using var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains(ErrorTestController.DiagnosticMarker, await response.Content.ReadAsStringAsync(Cancellation));
    }

    [Fact]
    public async Task Existing_json_error_body_and_content_type_are_preserved()
    {
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();

        using var response = await client.GetAsync("/__tests/errors/json", Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("{\"message\":\"Existing JSON response\"}", await response.Content.ReadAsStringAsync(Cancellation));
    }

    [Fact]
    public async Task Identity_access_denied_uses_the_shared_403_page()
    {
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();

        using var response = await client.GetAsync("/Identity/Account/AccessDenied", Cancellation);

        await AssertErrorAsync(response, HttpStatusCode.Forbidden, "Отказан достъп");
    }

    [Theory]
    [InlineData("GET", "/Admin/Dashboard/Index")]
    [InlineData("POST", "/Admin/Events/Approve/1")]
    public async Task Signed_in_user_without_admin_role_gets_403_without_redirect(string method, string path)
    {
        var password = await SetPasswordAsync(Reader);
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();
        await SignInAsync(client, Reader, password);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await client.SendAsync(request, Cancellation);

        await AssertErrorAsync(response, HttpStatusCode.Forbidden, "Отказан достъп");
    }

    [Fact]
    public async Task Anonymous_admin_request_redirects_once_to_the_login_page()
    {
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();

        using var response = await client.GetAsync("/Admin/Dashboard/Index", Cancellation);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var loginLocation = Assert.IsType<Uri>(response.Headers.Location);
        Assert.StartsWith("/Identity/Account/Login", loginLocation.IsAbsoluteUri ? loginLocation.PathAndQuery : loginLocation.OriginalString);
        if (loginLocation.IsAbsoluteUri)
        {
            Assert.Equal(client.BaseAddress!.Host, loginLocation.Host);
        }
        using var login = await client.GetAsync(loginLocation, Cancellation);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Null(login.Headers.Location);
    }

    [Fact]
    public async Task Admin_dashboard_remains_available_to_an_administrator()
    {
        var password = await SetPasswordAsync(Administrator);
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();
        await SignInAsync(client, Administrator, password);

        using var response = await client.GetAsync("/Admin/Dashboard/Index", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Административно табло", WebUtility.HtmlDecode(
            await response.Content.ReadAsStringAsync(Cancellation)));
    }

    [Fact]
    public async Task Post_without_antiforgery_token_returns_400_and_does_not_create_reservation()
    {
        var entity = AddEvent();
        await SaveAsync();
        var password = await SetPasswordAsync(Reader);
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();
        await SignInAsync(client, Reader, password);

        using var response = await client.PostAsync($"/Reservation/Reserve/{entity.Id}", null, Cancellation);

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "Невалидна заявка");
        Assert.False(await Db.Reservations.AnyAsync(Cancellation));
    }

    [Fact]
    public async Task Error_page_links_resolve_to_the_public_home_and_catalog()
    {
        await using var app = CreateApp();
        using var client = app.CreateBrowserClient();

        using var error = await client.GetAsync("/missing-link-test-path", Cancellation);
        var body = await AssertErrorAsync(error, HttpStatusCode.NotFound, "Страницата не е намерена");

        var actions = Regex.Match(body, "<div class=\"eh-error-actions\">([\\s\\S]*?)</div>").Groups[1].Value;
        var links = Regex.Matches(actions, "href=\"([^\"]+)\"").Select(match => match.Groups[1].Value).ToArray();
        Assert.Equal(new[] { "/", "/Event/All" }, links);
        foreach (var link in links)
        {
            using var response = await client.GetAsync(link, Cancellation);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    private ErrorTestApplication CreateApp(string? environment = null) =>
        new(Db.Database.GetConnectionString()!, environment);

    private async Task<string> SetPasswordAsync(string userId)
    {
        var password = $"aA8!{Convert.ToHexString(RandomNumberGenerator.GetBytes(18))}";
        var user = await Users.FindByIdAsync(userId);
        Assert.True((await Users.AddPasswordAsync(user!, password)).Succeeded);
        return password;
    }

    private static async Task SignInAsync(HttpClient client, string userId, string password)
    {
        const string loginPath = "/Identity/Account/Login";
        var login = await client.GetStringAsync(loginPath, Cancellation);
        var token = Regex.Match(login, "name=\"__RequestVerificationToken\"[^>]+value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = $"{userId}@eventhub.invalid",
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token)
        });
        using var response = await client.PostAsync(loginPath, form, Cancellation);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<string> AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string heading)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var body = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancellation));
        Assert.Contains($"Грешка {(int)status}", body);
        Assert.Contains($"id=\"eh-error-title\">{heading}</h1>", body);
        return body;
    }
}
