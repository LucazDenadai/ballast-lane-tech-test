using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc;

using NSubstitute;

using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;

namespace TaskBoard.Tasks.Api.Tests.Tasks;

/// <summary><c>PUT /tasks/{id}</c>: edit a task or move it to another column.</summary>
public sealed class UpdateTaskEndpointTests : IDisposable
{
    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
    private readonly TasksApiFactory _factory = new();
    private readonly HttpClient _client;
    private readonly TaskItem _task;

    public UpdateTaskEndpointTests()
    {
        _client = _factory.CreateClientFor(_john);
        _task = TaskItem.Create(_john.Id, "Old title", null, TaskItemStatus.ToDo, null, DateTimeOffset.UnixEpoch);
        _factory.Tasks.FindAsync(_task.Id, _john.Id, Arg.Any<CancellationToken>()).Returns(_task);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task PutTask_WithValidValues_Returns200WithTheUpdatedTask()
    {
        using var response = await _client.PutAsJsonAsync(TaskUri(_task.Id), new { title = "New title", status = "Done" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var task = await response.Content.ReadFromJsonAsync<TaskView>();
        task.ShouldNotBeNull();
        task.Title.ShouldBe("New title");
        task.Status.ShouldBe("Done");
        task.UpdatedAt.ShouldBeGreaterThan(task.CreatedAt);
        await _factory.Tasks.Received(1).UpdateAsync(_task, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PutTask_WithInvalidValues_Returns400()
    {
        using var response = await _client.PutAsJsonAsync(TaskUri(_task.Id), new { title = " " });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys.ShouldBe(["title"]);
    }

    [Fact]
    public async Task PutTask_WithAnUnknownIdOrAnotherUsersTask_Returns404AndChangesNothing()
    {
        using var response = await _client.PutAsJsonAsync(TaskUri(Guid.CreateVersion7()), new { title = "Mine now" });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await _factory.Tasks.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task PutTask_WithoutAToken_Returns401()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.PutAsJsonAsync(TaskUri(_task.Id), new { title = "Title" });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static Uri TaskUri(Guid id) => new($"/tasks/{id}", UriKind.Relative);
}
