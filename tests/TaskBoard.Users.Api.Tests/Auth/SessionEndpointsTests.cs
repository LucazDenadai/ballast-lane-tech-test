using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

using NSubstitute;

using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Sessions;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Security;
using TaskBoard.Users.Api.Auth;

namespace TaskBoard.Users.Api.Tests.Auth;

/// <summary>The refresh token travels only in an HttpOnly cookie scoped to <c>/auth</c> (ADR-0004); only the repositories are faked.</summary>
public sealed class SessionEndpointsTests : IDisposable
{
    private const string Password = "Kanban#Board2026";
    private const string ValidRefreshToken = "a-refresh-token-the-api-issued";

    private readonly User _john = User.Create("john@example.com", "John", new PasswordHasher().Hash(Password), DateTimeOffset.UnixEpoch);
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly RefreshToken _stored;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public SessionEndpointsTests()
    {
        _stored = RefreshToken.Create(_john.Id, SessionIssuer.Hash(ValidRefreshToken), DateTimeOffset.UtcNow, TimeSpan.FromDays(7));
        _users.FindByEmailAsync("john@example.com", Arg.Any<CancellationToken>()).Returns(_john);
        _users.FindByIdAsync(_john.Id, Arg.Any<CancellationToken>()).Returns(_john);
        _refreshTokens.FindByHashAsync(_stored.TokenHash, Arg.Any<CancellationToken>()).Returns(_stored);
        _refreshTokens.TryRevokeAsync(_stored.Id, Arg.Any<DateTimeOffset>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(true);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(_users).AddSingleton(_refreshTokens)));
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Login_SetsTheRefreshTokenInAStrictHttpOnlyCookieScopedToAuth()
    {
        using var response = await _client.PostAsJsonAsync(new Uri("/auth/login", UriKind.Relative), new { email = "john@example.com", password = Password });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie = RefreshCookieOf(response);
        cookie.HttpOnly.ShouldBeTrue();
        cookie.Secure.ShouldBeTrue();
        cookie.SameSite.ShouldBe(SameSiteMode.Strict);
        cookie.Path.ShouldBe("/auth");
        cookie.Expires.ShouldNotBeNull();
        cookie.Expires.Value.ShouldBeGreaterThan(DateTimeOffset.UtcNow.AddDays(6));
        await _refreshTokens.Received(1).AddAsync(
            Arg.Is<RefreshToken>(stored => stored.TokenHash == SessionIssuer.Hash(cookie.Value.ToString())), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Refresh_WithTheCookie_Returns200WithANewAccessTokenAndRotatesTheCookie()
    {
        using var response = await PostWithCookieAsync("/auth/refresh", ValidRefreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<AccessToken>())!.Token.ShouldNotBeNullOrEmpty();
        var cookie = RefreshCookieOf(response);
        cookie.Value.ToString().ShouldNotBe(ValidRefreshToken);
        cookie.Path.ShouldBe("/auth");
        cookie.HttpOnly.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    public async Task Refresh_WithoutAValidCookie_Returns401AndClearsTheCookie(string? refreshToken)
    {
        using var response = await PostWithCookieAsync("/auth/refresh", refreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.ShouldBe(RefreshSessionHandler.SessionEndedError);
        ShouldBeCleared(RefreshCookieOf(response));
    }

    [Fact]
    public async Task Logout_RevokesTheTokenClearsTheCookieAndReturns204()
    {
        using var response = await PostWithCookieAsync("/auth/logout", ValidRefreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        ShouldBeCleared(RefreshCookieOf(response));
        await _refreshTokens.Received(1).TryRevokeAsync(_stored.Id, Arg.Any<DateTimeOffset>(), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Refresh_WithAnAlreadyRotatedToken_Returns401AndClearsTheCookie()
    {
        _refreshTokens.TryRevokeAsync(_stored.Id, Arg.Any<DateTimeOffset>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>()).Returns(false);

        using var response = await PostWithCookieAsync("/auth/refresh", ValidRefreshToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        ShouldBeCleared(RefreshCookieOf(response));
        await _refreshTokens.Received(1).RevokeAllAsync(_john.Id, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("/auth/refresh")]
    [InlineData("/auth/logout")]
    public async Task RefreshAndLogout_WithoutTheScriptHeader_Return403AndTouchNothing(string path)
    {
        // A plain form post from another localhost port is "same site" and would carry the cookie (CSRF).
        using var response = await PostWithCookieAsync(path, ValidRefreshToken, withScriptHeader: false);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Headers.Contains(HeaderNames.SetCookie).ShouldBeFalse();
        await _refreshTokens.DidNotReceiveWithAnyArgs().FindByHashAsync(default!, default);
    }

    [Theory]
    [InlineData("/auth/refresh")]
    [InlineData("/auth/logout")]
    public async Task RefreshAndLogout_WithAnEmptyScriptHeader_Return403(string path)
    {
        using var response = await PostWithCookieAsync(path, ValidRefreshToken, scriptHeaderValue: "");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await _refreshTokens.DidNotReceiveWithAnyArgs().FindByHashAsync(default!, default);
    }

    [Fact]
    public async Task Logout_WithoutACookie_StillReturns204()
    {
        using var response = await PostWithCookieAsync("/auth/logout", null);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task<HttpResponseMessage> PostWithCookieAsync(
        string path, string? refreshToken, bool withScriptHeader = true, string scriptHeaderValue = "1")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative));
        if (withScriptHeader)
        {
            request.Headers.Add(AuthController.ScriptHeader, scriptHeaderValue);
        }

        if (refreshToken is not null)
        {
            request.Headers.Add("Cookie", $"{RefreshCookie.Name}={refreshToken}");
        }

        return await _client.SendAsync(request);
    }

    private static SetCookieHeaderValue RefreshCookieOf(HttpResponseMessage response) =>
        SetCookieHeaderValue.ParseList([.. response.Headers.GetValues(HeaderNames.SetCookie)])
            .Single(cookie => cookie.Name == RefreshCookie.Name);

    private static void ShouldBeCleared(SetCookieHeaderValue cookie)
    {
        cookie.Value.ToString().ShouldBeEmpty();
        cookie.Path.ShouldBe("/auth");
        cookie.HttpOnly.ShouldBeTrue();
        cookie.Secure.ShouldBeTrue();
        cookie.SameSite.ShouldBe(SameSiteMode.Strict);
        cookie.Expires.ShouldNotBeNull();
        cookie.Expires.Value.ShouldBeLessThan(DateTimeOffset.UtcNow);
    }
}
