using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Login;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Users.Api.Tests.Auth;

/// <summary><c>POST /auth/login</c> with the real password hasher and token service; only the repositories are faked.</summary>
public sealed class LoginEndpointTests : IDisposable
{
    private const string Password = "Kanban#Board2026";
    private static readonly Uri LoginUri = new("/auth/login", UriKind.Relative);

    private readonly User _john = User.Create("john@example.com", "John", new PasswordHasher().Hash(Password), DateTimeOffset.UnixEpoch);
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public LoginEndpointTests()
    {
        _users.FindByEmailAsync("john@example.com", Arg.Any<CancellationToken>()).Returns(_john);
        _users.FindByIdAsync(_john.Id, Arg.Any<CancellationToken>()).Returns(_john);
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
    public async Task PostLogin_WithTheRightPassword_Returns200WithATokenThatOpensUsersMe()
    {
        using var response = await _client.PostAsJsonAsync(LoginUri, new { email = "john@example.com", password = Password });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = await response.Content.ReadFromJsonAsync<AccessToken>();
        token.ShouldNotBeNull();
        token.ExpiresAt.ShouldBeGreaterThan(DateTimeOffset.UtcNow);
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("refresh", Case.Insensitive);
        await _refreshTokens.Received(1).AddAsync(Arg.Is<RefreshToken>(stored => stored.UserId == _john.Id), Arg.Any<CancellationToken>());

        using var me = new HttpRequestMessage(HttpMethod.Get, new Uri("/users/me", UriKind.Relative));
        me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        using var meResponse = await _client.SendAsync(me);
        meResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("john@example.com", "Wrong#Password1")]
    [InlineData("mary@example.com", Password)]
    [InlineData(null, null)]
    public async Task PostLogin_WithBadCredentials_Returns401WithTheSameGenericMessage(string? email, string? password)
    {
        using var response = await _client.PostAsJsonAsync(LoginUri, new { email, password });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.ShouldNotBeNull();
        problem.Detail.ShouldBe(LoginHandler.InvalidCredentialsError);
    }
}
