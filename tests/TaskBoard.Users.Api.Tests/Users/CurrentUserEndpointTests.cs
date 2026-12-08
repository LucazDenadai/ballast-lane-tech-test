using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

using TaskBoard.Application.Common.Authentication;
using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;
using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Users.Api.Tests.Users;

/// <summary><c>GET /users/me</c>: the authorized endpoint of the Users API, with real JWT validation (ADR-0004, ADR-0006).</summary>
public sealed class CurrentUserEndpointTests : IDisposable
{
    private static readonly Uri MeUri = new("/users/me", UriKind.Relative);

    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CurrentUserEndpointTests()
    {
        _users.FindByIdAsync(_john.Id, Arg.Any<CancellationToken>()).Returns(_john);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(_users)));
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetMe_WithAValidToken_Returns200WithTheUser()
    {
        using var response = await GetMeAsync(IssueToken(_john, TimeProvider.System));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<UserView>()).ShouldBe(new UserView(_john.Id, "John", "john@example.com"));
    }

    [Fact]
    public async Task GetMe_WithoutAToken_Returns401ProblemDetails()
    {
        using var response = await GetMeAsync(token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task GetMe_WithAnExpiredToken_Returns401()
    {
        var anHourAgo = new FixedTimeProvider(DateTimeOffset.UtcNow.AddHours(-1));

        using var response = await GetMeAsync(IssueToken(_john, anHourAgo));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WithATokenSignedWithAnotherKey_Returns401()
    {
        var otherKey = new JwtOptions { SigningKey = "another-signing-key-that-is-long-enough!" };
        var token = new JwtTokenService(Options.Create(otherKey), TimeProvider.System).CreateAccessToken(_john).Token;

        using var response = await GetMeAsync(token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMe_WhenTheTokenOwnerNoLongerExists_Returns401()
    {
        var deleted = User.Create("gone@example.com", "Gone", "hash", DateTimeOffset.UnixEpoch);

        using var response = await GetMeAsync(IssueToken(deleted, TimeProvider.System));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private string IssueToken(User user, TimeProvider clock) =>
        new JwtTokenService(_factory.Services.GetRequiredService<IOptions<JwtOptions>>(), clock).CreateAccessToken(user).Token;

    private async Task<HttpResponseMessage> GetMeAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, MeUri);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await _client.SendAsync(request);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
