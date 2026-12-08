using TaskBoard.Application.Tasks;
using TaskBoard.Application.Tasks.ListTasks;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tests.Tasks.ListTasks;

public class ListTasksHandlerTests
{
    private static readonly Guid Me = Guid.CreateVersion7();
    private static readonly Guid SomeoneElse = Guid.CreateVersion7();

    private readonly FakeTaskRepository _tasks = new();

    [Fact]
    public async Task HandleAsync_ReturnsOnlyTheOwnersTasks()
    {
        var mine = TaskItem.Create(Me, "Mine", null, TaskItemStatus.ToDo, null, DateTimeOffset.UnixEpoch);
        _tasks.Tasks.AddRange([mine, TaskItem.Create(SomeoneElse, "Theirs", null, TaskItemStatus.ToDo, null, DateTimeOffset.UnixEpoch)]);

        var views = await new ListTasksHandler(_tasks).HandleAsync(Me, CancellationToken.None);

        views.ShouldBe([TaskView.From(mine)]);
    }

    [Fact]
    public async Task HandleAsync_WithNoTasks_ReturnsAnEmptyList() =>
        (await new ListTasksHandler(_tasks).HandleAsync(Me, CancellationToken.None)).ShouldBeEmpty();
}
