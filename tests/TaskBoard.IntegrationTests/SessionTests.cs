using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.IntegrationTests;

/// <summary>Refresh-token rotation, reuse detection and logout against the real <c>refresh_tokens</c> table (ADR-0004, ADR-0008).</summary>
[Collection(StackFixture.Collection)]
public sealed class SessionTests(StackFixture stack) : IAsyncLifetime
{
    public Task InitializeAsync() => stack.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Refresh_RotatesTheCookie_AndTheNewAccessTokenWorksOnTheTasksApi()
    {
        var (_, cookie) = await stack.SignUpAndLogInAsync("ana@example.com", "Ana");
        using var users = stack.CreateUsersClient();

        using var refreshed = await PostWithCookieAsync(users, "/auth/refresh", cookie);

        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
        StackFixture.RefreshCookieOf(refreshed).ShouldNotBeNull().ShouldNotBe(cookie);
        var token = (await refreshed.Content.ReadFromJsonAsync<StackFixture.TokenBody>())!.Token;
        using var tasks = stack.CreateTasksClient(token);
        (await tasks.GetAsync(new Uri("/tasks", UriKind.Relative))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ReusingARotatedCookie_IsRefused_AndEndsEverySessionOfThatUser()
    {
        var (_, cookie) = await stack.SignUpAndLogInAsync("ana@example.com", "Ana");
        using var users = stack.CreateUsersClient();
        using var first = await PostWithCookieAsync(users, "/auth/refresh", cookie);
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var rotated = StackFixture.RefreshCookieOf(first).ShouldNotBeNull();

        using var reuse = await PostWithCookieAsync(users, "/auth/refresh", cookie);
        using var afterReuse = await PostWithCookieAsync(users, "/auth/refresh", rotated);

        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        afterReuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_EndsTheSession()
    {
        var (_, cookie) = await stack.SignUpAndLogInAsync("ana@example.com", "Ana");
        using var users = stack.CreateUsersClient();

        using var logout = await PostWithCookieAsync(users, "/auth/logout", cookie);
        using var refresh = await PostWithCookieAsync(users, "/auth/refresh", cookie);

        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        refresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<HttpResponseMessage> PostWithCookieAsync(HttpClient users, string path, string cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative));
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add(StackFixture.ScriptHeader, "1");
        return await users.SendAsync(request);
    }
}
