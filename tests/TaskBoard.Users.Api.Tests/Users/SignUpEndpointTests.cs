using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using TaskBoard.Application.Users;
using TaskBoard.Application.Users.SignUp;
using TaskBoard.Domain.Users;

namespace TaskBoard.Users.Api.Tests.Users;

/// <summary>The real HTTP pipeline with the data-access ports replaced by fakes (ADR-0006).</summary>
public sealed class SignUpEndpointTests : IDisposable
{
    private const string StrongPassword = "Kanban#Board2026";
    private static readonly Uri UsersUri = new("/users", UriKind.Relative);

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public SignUpEndpointTests()
    {
        _users.TryAddAsync(default!, default).ReturnsForAnyArgs(true);
        var passwordHasher = Substitute.For<IPasswordHasher>();
        passwordHasher.Hash(default!).ReturnsForAnyArgs("secret-hash");

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(_users);
                services.AddSingleton(passwordHasher);
            }));
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task PostUsers_WithValidData_Returns201WithLocationAndTheUser()
    {
        using var response = await _client.PostAsJsonAsync(UsersUri, new { name = "John", email = "John@Example.com", password = StrongPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location.ShouldBe(new Uri("/users/me", UriKind.Relative));
        var user = await response.Content.ReadFromJsonAsync<UserView>();
        user.ShouldNotBeNull();
        user.Name.ShouldBe("John");
        user.Email.ShouldBe("john@example.com");
        user.Id.ShouldNotBe(Guid.Empty);
        await _users.Received(1).TryAddAsync(Arg.Is<User>(stored => stored.PasswordHash == "secret-hash"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostUsers_NeverReturnsThePasswordOrItsHash()
    {
        using var response = await _client.PostAsJsonAsync(UsersUri, new { name = "John", email = "john@example.com", password = StrongPassword });

        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain(StrongPassword);
        body.ShouldNotContain("secret-hash");
        body.ShouldNotContain("password", Case.Insensitive);
    }

    [Fact]
    public async Task PostUsers_WithAWeakPassword_Returns400ListingEveryBrokenRule()
    {
        using var response = await _client.PostAsJsonAsync(UsersUri, new { name = "John", email = "john@example.com", password = "john" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem.ShouldNotBeNull();
        problem.Errors["password"].ShouldBe(PasswordPolicy.Check("john", "john@example.com"));
        await _users.DidNotReceiveWithAnyArgs().TryAddAsync(default!, default);
    }

    [Fact]
    public async Task PostUsers_WithMissingFields_Returns400NamingEachField()
    {
        using var response = await _client.PostAsJsonAsync(UsersUri, new { });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe(["name", "email", "password"], ignoreOrder: true);
    }

    [Fact]
    public async Task PostUsers_WithAnEmailAlreadyRegistered_Returns409()
    {
        _users.TryAddAsync(default!, default).ReturnsForAnyArgs(false);

        using var response = await _client.PostAsJsonAsync(UsersUri, new { name = "John", email = "john@example.com", password = StrongPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.ShouldNotBeNull();
        problem.Detail.ShouldBe(SignUpHandler.DuplicateEmailError);
    }

    [Fact]
    public async Task PostUsers_WhenSomethingUnexpectedFails_Returns500WithoutTheDetails()
    {
        _users.TryAddAsync(default!, default).ThrowsAsyncForAnyArgs(new InvalidOperationException("connection to 10.0.0.5 refused"));

        using var response = await _client.PostAsJsonAsync(UsersUri, new { name = "John", email = "john@example.com", password = StrongPassword });

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("10.0.0.5");
    }
}
