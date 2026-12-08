using System.Net;

using NSubstitute;

using TaskBoard.Domain.Users;

namespace TaskBoard.Tasks.Api.Tests.Tasks;

/// <summary><c>DELETE /tasks/{id}</c>: only the owner can delete, and another user's task is a 404.</summary>
public sealed class DeleteTaskEndpointTests : IDisposable
{
    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);
    private readonly Guid _taskId = Guid.CreateVersion7();
    private readonly TasksApiFactory _factory = new();
    private readonly HttpClient _client;

    public DeleteTaskEndpointTests()
    {
        _client = _factory.CreateClientFor(_john);
        _factory.Tasks.DeleteAsync(_taskId, _john.Id, Arg.Any<CancellationToken>()).Returns(true);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task DeleteTask_WithOneOfMyTasks_Returns204()
    {
        using var response = await _client.DeleteAsync(TaskUri(_taskId));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteTask_WithAnUnknownIdOrAnotherUsersTask_Returns404()
    {
        using var response = await _client.DeleteAsync(TaskUri(Guid.CreateVersion7()));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteTask_WithoutAToken_Returns401AndDeletesNothing()
    {
        using var anonymous = _factory.CreateClient();

        using var response = await anonymous.DeleteAsync(TaskUri(_taskId));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await _factory.Tasks.DidNotReceiveWithAnyArgs().DeleteAsync(default, default, default);
    }

    private static Uri TaskUri(Guid id) => new($"/tasks/{id}", UriKind.Relative);
}
