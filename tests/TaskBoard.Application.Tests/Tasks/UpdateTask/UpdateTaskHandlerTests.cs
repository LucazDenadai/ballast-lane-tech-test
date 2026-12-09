using Microsoft.Extensions.Time.Testing;

using TaskBoard.Application.Common;
using TaskBoard.Application.Tasks.UpdateTask;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tests.Tasks.UpdateTask;

public class UpdateTaskHandlerTests
{
    // 2026-12-08 10:00 UTC: 2026-12-07 is still today in UTC-12, so the first date over everywhere is 2026-12-06.
    // The task was created a week earlier, with a due date now in the past.
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly PastDueDate = new(2026, 12, 3);
    private static readonly Guid Me = Guid.CreateVersion7();

    private readonly FakeTaskRepository _tasks = new();
    private readonly TaskItem _task = TaskItem.Create(Me, "Old title", null, TaskItemStatus.ToDo, PastDueDate, Now.AddDays(-7));
    private readonly UpdateTaskHandler _handler;

    public UpdateTaskHandlerTests()
    {
        _tasks.Tasks.Add(_task);
        _handler = new UpdateTaskHandler(_tasks, new FakeTimeProvider(Now));
    }

    [Fact]
    public async Task HandleAsync_WithValidValues_SavesThemAndRefreshesUpdatedAt()
    {
        var result = await _handler.HandleAsync(
            new UpdateTaskCommand(_task.Id, Me, "New title", "Details", "Done", new DateOnly(2026, 12, 8)), CancellationToken.None);

        result.Value.Title.ShouldBe("New title");
        result.Value.Status.ShouldBe("Done");
        result.Value.DueDate.ShouldBe(new DateOnly(2026, 12, 8));
        result.Value.UpdatedAt.ShouldBe(Now);
        _tasks.Updated.ShouldBe([_task]);
    }

    [Fact]
    public async Task HandleAsync_WithoutAStatus_KeepsTheCurrentOne()
    {
        _task.Update("Old title", null, TaskItemStatus.InProgress, PastDueDate, Now.AddDays(-1));

        var result = await _handler.HandleAsync(new UpdateTaskCommand(_task.Id, Me, "Renamed", null, null, PastDueDate), CancellationToken.None);

        result.Value.Status.ShouldBe("InProgress");
    }

    [Fact]
    public async Task HandleAsync_KeepingAPastDueDate_IsAllowed()
    {
        var result = await _handler.HandleAsync(new UpdateTaskCommand(_task.Id, Me, "Renamed", null, "ToDo", PastDueDate), CancellationToken.None);

        result.Value.Title.ShouldBe("Renamed");
    }

    [Fact]
    public async Task HandleAsync_ChangingTheDueDateToBeforeToday_NamesTheDueDate()
    {
        var result = await _handler.HandleAsync(
            new UpdateTaskCommand(_task.Id, Me, "Title", null, "ToDo", new DateOnly(2026, 12, 6)), CancellationToken.None);

        result.Error.ShouldBeOfType<ValidationError>().Fields.Keys.ShouldBe(["dueDate"]);
        _tasks.Updated.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithInvalidValues_NamesEachFieldAndChangesNothing()
    {
        var result = await _handler.HandleAsync(
            new UpdateTaskCommand(_task.Id, Me, " ", new string('a', 2001), "Blocked", null), CancellationToken.None);

        result.Error.ShouldBeOfType<ValidationError>().Fields.Keys.ShouldBe(["title", "description", "status"], ignoreOrder: true);
        _task.Title.ShouldBe("Old title");
        _tasks.Updated.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithAnotherUsersTaskOrAnUnknownId_ReturnsNotFound()
    {
        (await _handler.HandleAsync(new UpdateTaskCommand(_task.Id, Guid.CreateVersion7(), "Mine now", null, null, null), CancellationToken.None))
            .Error.ShouldBeOfType<NotFoundError>();
        (await _handler.HandleAsync(new UpdateTaskCommand(Guid.CreateVersion7(), Me, "Title", null, null, null), CancellationToken.None))
            .Error.ShouldBeOfType<NotFoundError>();
        _task.Title.ShouldBe("Old title");
    }
}
