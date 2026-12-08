using TaskBoard.Application.Common;
using TaskBoard.Application.Tasks.DeleteTask;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tests.Tasks.DeleteTask;

public class DeleteTaskHandlerTests
{
    private static readonly Guid Me = Guid.CreateVersion7();

    private readonly FakeTaskRepository _tasks = new();
    private readonly TaskItem _mine = TaskItem.Create(Me, "Mine", null, TaskItemStatus.ToDo, null, DateTimeOffset.UnixEpoch);

    public DeleteTaskHandlerTests() => _tasks.Tasks.Add(_mine);

    [Fact]
    public async Task HandleAsync_WithOneOfMyTasks_DeletesIt()
    {
        var result = await new DeleteTaskHandler(_tasks).HandleAsync(_mine.Id, Me, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        _tasks.Tasks.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithAnotherUsersTaskOrAnUnknownId_ReturnsNotFoundAndKeepsTheTask()
    {
        var handler = new DeleteTaskHandler(_tasks);

        (await handler.HandleAsync(_mine.Id, Guid.CreateVersion7(), CancellationToken.None)).Error.ShouldBeOfType<NotFoundError>();
        (await handler.HandleAsync(Guid.CreateVersion7(), Me, CancellationToken.None)).Error.ShouldBeOfType<NotFoundError>();
        _tasks.Tasks.ShouldBe([_mine]);
    }
}
