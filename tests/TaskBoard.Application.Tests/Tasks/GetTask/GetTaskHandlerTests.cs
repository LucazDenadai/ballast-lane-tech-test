using TaskBoard.Application.Common;
using TaskBoard.Application.Tasks;
using TaskBoard.Application.Tasks.GetTask;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tests.Tasks.GetTask;

public class GetTaskHandlerTests
{
    private static readonly Guid Me = Guid.CreateVersion7();

    private readonly FakeTaskRepository _tasks = new();
    private readonly TaskItem _mine = TaskItem.Create(Me, "Mine", null, TaskItemStatus.ToDo, null, DateTimeOffset.UnixEpoch);

    public GetTaskHandlerTests() => _tasks.Tasks.Add(_mine);

    [Fact]
    public async Task HandleAsync_WithOneOfMyTasks_ReturnsIt() =>
        (await new GetTaskHandler(_tasks).HandleAsync(_mine.Id, Me, CancellationToken.None)).Value.ShouldBe(TaskView.From(_mine));

    [Fact]
    public async Task HandleAsync_WithAnotherUsersTaskOrAnUnknownId_ReturnsNotFound()
    {
        var handler = new GetTaskHandler(_tasks);

        (await handler.HandleAsync(_mine.Id, Guid.CreateVersion7(), CancellationToken.None)).Error.ShouldBeOfType<NotFoundError>();
        (await handler.HandleAsync(Guid.CreateVersion7(), Me, CancellationToken.None)).Error.ShouldBeOfType<NotFoundError>();
    }
}
