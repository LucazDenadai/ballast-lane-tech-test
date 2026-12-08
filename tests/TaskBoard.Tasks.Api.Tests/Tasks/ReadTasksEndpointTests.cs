using System.Net;
using System.Net.Http.Json;

using NSubstitute;

using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Tasks;
using TaskBoard.Domain.Users;

namespace TaskBoard.Tasks.Api.Tests.Tasks;

/// <summary><c>GET /tasks</c> and <c>GET /tasks/{id}</c>: always scoped to the token's user.</summary>
public sealed class ReadTasksEndpointTests : IDisposable
{
    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
    private readonly TasksApiFactory _factory = new();
    private readonly HttpClient _client;
    private readonly TaskItem _task;

    public ReadTasksEndpointTests()
    {
        _client = _factory.CreateClientFor(_john);
        _task = TaskItem.Create(_john.Id, "Write the README", null, TaskItemStatus.ToDo, null, DateTimeOffset.UnixEpoch);
        _factory.Tasks.ListByOwnerAsync(_john.Id, Arg.Any<CancellationToken>()).Returns([_task]);
        _factory.Tasks.FindAsync(_task.Id, _john.Id, Arg.Any<CancellationToken>()).Returns(_task);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetTasks_ReturnsTheCallersTasks()
    {
        var tasks = await _client.GetFromJsonAsync<TaskView[]>(new Uri("/tasks", UriKind.Relative));

        tasks.ShouldBe([TaskView.From(_task)]);
    }

    [Fact]
    public async Task GetTask_WithOneOfMyTasks_Returns200()
    {
        var task = await _client.GetFromJsonAsync<TaskView>(new Uri($"/tasks/{_task.Id}", UriKind.Relative));

        task.ShouldBe(TaskView.From(_task));
    }

    [Fact]
    public async Task GetTask_WithAnUnknownIdOrAnotherUsersTask_Returns404()
    {
        using var response = await _client.GetAsync(new Uri($"/tasks/{Guid.CreateVersion7()}", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task GetTasks_WithoutAToken_Returns401()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.GetAsync(new Uri("/tasks", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
