using Microsoft.Extensions.Time.Testing;

using TaskBoard.Application.Common;
using TaskBoard.Application.Tasks;
using TaskBoard.Application.Tasks.CreateTask;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tests.Tasks.CreateTask;

public class CreateTaskHandlerTests
{
    // 2026-12-08 10:00 UTC: 2026-12-07 is still today in UTC-12, so the first date over everywhere is 2026-12-06.
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Owner = Guid.CreateVersion7();

    private readonly FakeTaskRepository _tasks = new();
    private readonly CreateTaskHandler _handler;

    public CreateTaskHandlerTests() => _handler = new CreateTaskHandler(_tasks, new FakeTimeProvider(Now));

    [Fact]
    public async Task HandleAsync_WithATitleOnly_StoresAToDoTaskWithoutDueDateForTheOwner()
    {
        var result = await _handler.HandleAsync(new CreateTaskCommand(Owner, "Write the README", null, null, null), CancellationToken.None);

        var task = _tasks.Tasks.ShouldHaveSingleItem();
        task.OwnerId.ShouldBe(Owner);
        task.Status.ShouldBe(TaskItemStatus.ToDo);
        task.DueDate.ShouldBeNull();
        result.Value.ShouldBe(TaskView.From(task));
    }

    [Theory]
    [InlineData("2026-12-08")]
    [InlineData("2026-12-31")]
    public async Task HandleAsync_WithEveryFieldAndADueDateFromToday_StoresThem(string dueDate)
    {
        var due = DateOnly.Parse(dueDate, System.Globalization.CultureInfo.InvariantCulture);

        var result = await _handler.HandleAsync(new CreateTaskCommand(Owner, "Demo", "Prepare the demo", "InProgress", due), CancellationToken.None);

        result.Value.Status.ShouldBe("InProgress");
        result.Value.Description.ShouldBe("Prepare the demo");
        result.Value.DueDate.ShouldBe(due);
    }

    [Fact]
    public async Task HandleAsync_WithInvalidFields_ReturnsAnErrorForEachFieldAndStoresNothing()
    {
        var command = new CreateTaskCommand(Owner, " ", new string('a', 2001), "Blocked", new DateOnly(2026, 12, 6));

        var result = await _handler.HandleAsync(command, CancellationToken.None);

        var error = result.Error.ShouldBeOfType<ValidationError>();
        error.Fields.Keys.ShouldBe(["title", "description", "status", "dueDate"], ignoreOrder: true);
        _tasks.Tasks.ShouldBeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithADueDateBeforeToday_NamesTheDueDate()
    {
        var result = await _handler.HandleAsync(
            new CreateTaskCommand(Owner, "Late", null, null, new DateOnly(2026, 12, 6)), CancellationToken.None);

        result.Error.ShouldBeOfType<ValidationError>().Fields.Keys.ShouldBe(["dueDate"]);
    }

    [Fact]
    public async Task HandleAsync_WithTodayWestOfUtcAfterUtcMidnight_StoresIt()
    {
        // 23:00 on 2026-12-08 in Brazil (UTC-3) is already 2026-12-09 in UTC (#126).
        var handler = new CreateTaskHandler(_tasks, new FakeTimeProvider(new DateTimeOffset(2026, 12, 9, 2, 0, 0, TimeSpan.Zero)));

        var result = await handler.HandleAsync(
            new CreateTaskCommand(Owner, "Tonight", null, null, new DateOnly(2026, 12, 8)), CancellationToken.None);

        result.Value.DueDate.ShouldBe(new DateOnly(2026, 12, 8));
    }

    [Theory]
    [InlineData(11, 59, true)]
    [InlineData(12, 0, false)]
    public async Task HandleAsync_WithYesterdayInUtc_AcceptsItUntilItIsOverInUtcMinus12(int hour, int minute, bool accepted)
    {
        var handler = new CreateTaskHandler(_tasks, new FakeTimeProvider(new DateTimeOffset(2026, 12, 8, hour, minute, 0, TimeSpan.Zero)));

        var result = await handler.HandleAsync(
            new CreateTaskCommand(Owner, "Edge", null, null, new DateOnly(2026, 12, 7)), CancellationToken.None);

        result.IsSuccess.ShouldBe(accepted);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("todo")]
    public async Task HandleAsync_AcceptsOnlyTheExactStatusNames(string status)
    {
        var result = await _handler.HandleAsync(new CreateTaskCommand(Owner, "Title", null, status, null), CancellationToken.None);

        result.Error.ShouldBeOfType<ValidationError>().Fields.Keys.ShouldBe(["status"]);
    }
}
