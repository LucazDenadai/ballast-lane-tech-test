extern alias TasksApi;
extern alias UsersApi;

using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Infrastructure.Persistence;

using Testcontainers.PostgreSql;

namespace TaskBoard.IntegrationTests;

/// <summary>
/// The whole backend in one process (ADR-0008): one throw-away PostgreSQL migrated with the real migrations, and
/// both APIs in memory pointed at it. Nothing is faked. Tests call <see cref="ResetAsync"/> first.
/// </summary>
public sealed class StackFixture : IAsyncLifetime
{
    public const string Collection = "Stack";

    /// <summary>Meets the password policy of ADR-0004 for any test email.</summary>
    public const string Password = "Integration#Test2026";

    /// <summary>Required by the cookie endpoints (ADR-0004).</summary>
    public const string ScriptHeader = "X-TaskBoard-Client";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public WebApplicationFactory<UsersApi::Program> UsersApi { get; private set; } = null!;

    public WebApplicationFactory<TasksApi::Program> TasksApi { get; private set; } = null!;

    private bool HostsCreated => UsersApi is not null;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        // Read by both Program.cs files while they build, before any test hook could run; overrides appsettings.
        Environment.SetEnvironmentVariable("ConnectionStrings__TaskBoard", _container.GetConnectionString());

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        UsersApi = new WebApplicationFactory<UsersApi::Program>();
        TasksApi = new WebApplicationFactory<TasksApi::Program>();
    }

    public async Task DisposeAsync()
    {
        // If the container failed to start, the hosts were never created: keep the real error visible.
        if (HostsCreated)
        {
            await UsersApi.DisposeAsync();
            await TasksApi.DisposeAsync();
        }

        await _container.DisposeAsync();
    }

    public TaskBoardDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<TaskBoardDbContext>().UseNpgsql(_container.GetConnectionString()).Options);

    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE users CASCADE");
    }

    /// <summary>Cookies are handled by hand, so tests can replay an old refresh cookie.</summary>
    public HttpClient CreateUsersClient() =>
        UsersApi.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    public HttpClient CreateTasksClient(string accessToken)
    {
        var client = TasksApi.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    /// <summary>Signs up through the Users API and logs in; returns the access token and the refresh cookie.</summary>
    public async Task<(string AccessToken, string RefreshCookie)> SignUpAndLogInAsync(string email, string name)
    {
        using var users = CreateUsersClient();
        using var signUp = await users.PostAsJsonAsync(new Uri("/users", UriKind.Relative), new { name, email, password = Password });
        signUp.EnsureSuccessStatusCode();

        return await LogInAsync(users, email, Password);
    }

    public static async Task<(string AccessToken, string RefreshCookie)> LogInAsync(HttpClient users, string email, string password)
    {
        using var login = await users.PostAsJsonAsync(new Uri("/auth/login", UriKind.Relative), new { email, password });
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<TokenBody>();
        return (body!.Token, RefreshCookieOf(login)!);
    }

    /// <summary>The <c>name=value</c> pair of the refresh cookie a response sets; null when it sets none or clears it.</summary>
    public static string? RefreshCookieOf(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.Select(cookie => cookie.Split(';')[0])
                .FirstOrDefault(pair => pair.StartsWith("taskboard_refresh=", StringComparison.Ordinal) && pair.Length > "taskboard_refresh=".Length)
            : null;

    public sealed record TokenBody(string Token, DateTimeOffset ExpiresAt);
}

[CollectionDefinition(StackFixture.Collection)]
public sealed class StackCollectionDefinition : ICollectionFixture<StackFixture>;
