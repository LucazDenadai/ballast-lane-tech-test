using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc;

using NSubstitute;

using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;

namespace TaskBoard.Tasks.Api.Tests.Tasks;

/// <summary><c>POST /tasks</c>, with a token issued exactly as the Users API issues it (#23).</summary>
public sealed class CreateTaskEndpointTests : IDisposable
{
    private static readonly Uri TasksUri = new("/tasks", UriKind.Relative);

    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
    private readonly TasksApiFactory _factory = new();
    private readonly HttpClient _client;

    public CreateTaskEndpointTests() => _client = _factory.CreateClientFor(_john);

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task PostTasks_WithATitleOnly_Returns201WithLocationAndAToDoTask()
    {
        using var response = await _client.PostAsJsonAsync(TasksUri, new { title = "Write the README" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var task = await response.Content.ReadFromJsonAsync<TaskView>();
        task.ShouldNotBeNull();
        task.Title.ShouldBe("Write the README");
        task.Status.ShouldBe("ToDo");
        task.DueDate.ShouldBeNull();
        response.Headers.Location.ShouldBe(new Uri($"/tasks/{task.Id}", UriKind.Relative));
    }

    [Fact]
    public async Task PostTasks_WithEveryField_ReturnsThemAll()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        using var response = await _client.PostAsJsonAsync(
            TasksUri, new { title = "Demo", description = "Prepare it", status = "InProgress", dueDate = today });

        var task = await response.Content.ReadFromJsonAsync<TaskView>();
        task.ShouldNotBeNull();
        task.ShouldBe(task with { Title = "Demo", Description = "Prepare it", Status = "InProgress", DueDate = today });
    }

    [Fact]
    public async Task PostTasks_WithAnOwnerIdInTheBody_StillMakesTheCallerTheOwner()
    {
        using var response = await _client.PostAsJsonAsync(TasksUri, new { title = "Mine", ownerId = Guid.CreateVersion7() });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        await _factory.Tasks.Received(1).AddAsync(Arg.Is<TaskItem>(task => task.OwnerId == _john.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PostTasks_WithMalformedJson_Returns400WithoutInternalTypeNames()
    {
        using var content = new StringContent("""{"title":"x","dueDate":"not a date"}""", System.Text.Encoding.UTF8, "application/json");

        using var response = await _client.PostAsync(TasksUri, content);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("The input was not valid.");
        body.ShouldNotContain("TaskBoard.");
    }

    [Fact]
    public async Task PostTasks_WithInvalidFields_Returns400NamingEachField()
    {
        var overEverywhere = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2);

        using var response = await _client.PostAsJsonAsync(
            TasksUri, new { title = " ", description = new string('a', 2001), status = "Blocked", dueDate = overEverywhere });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem.ShouldNotBeNull();
        problem.Errors.Keys.ShouldBe(["title", "description", "status", "dueDate"], ignoreOrder: true);
        await _factory.Tasks.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task PostTasks_WithoutAToken_Returns401()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.PostAsJsonAsync(TasksUri, new { title = "Title" });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
