using TaskBoard.Domain.Tasks;

namespace TaskBoard.Domain.Tests.Tasks;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Owner = Guid.CreateVersion7();

    [Fact]
    public void Create_WithValidData_TrimsTheTitleAndSetsBothTimestamps()
    {
        var task = TaskItem.Create(Owner, "  Write the README ", "Setup steps", TaskItemStatus.InProgress, new DateOnly(2026, 12, 9), Now);

        task.Id.Version.ShouldBe(7);
        task.OwnerId.ShouldBe(Owner);
        task.Title.ShouldBe("Write the README");
        task.Description.ShouldBe("Setup steps");
        task.Status.ShouldBe(TaskItemStatus.InProgress);
        task.DueDate.ShouldBe(new DateOnly(2026, 12, 9));
        task.CreatedAt.ShouldBe(Now);
        task.UpdatedAt.ShouldBe(Now);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithABlankDescription_StoresNoDescription(string? description) =>
        TaskItem.Create(Owner, "Title", description, TaskItemStatus.ToDo, null, Now).Description.ShouldBeNull();

    [Theory]
    [InlineData("A", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void IsValidTitle_RequiresNonBlankText(string title, bool expected) =>
        TaskItem.IsValidTitle(title).ShouldBe(expected);

    [Fact]
    public void IsValidTitle_AcceptsUpTo200CharactersAfterTrimming()
    {
        TaskItem.IsValidTitle(new string('a', TaskItem.TitleMaxLength) + "  ").ShouldBeTrue();
        TaskItem.IsValidTitle(new string('a', TaskItem.TitleMaxLength + 1)).ShouldBeFalse();
    }

    [Fact]
    public void IsValidDescription_AcceptsNothingOrUpTo2000Characters()
    {
        TaskItem.IsValidDescription(null).ShouldBeTrue();
        TaskItem.IsValidDescription(new string('a', TaskItem.DescriptionMaxLength)).ShouldBeTrue();
        TaskItem.IsValidDescription(new string('a', TaskItem.DescriptionMaxLength + 1)).ShouldBeFalse();
    }

    [Fact]
    public void Update_ReplacesTheEditableFieldsAndRefreshesUpdatedAt()
    {
        var task = TaskItem.Create(Owner, "Old", "Old text", TaskItemStatus.ToDo, null, Now);
        var later = Now.AddHours(1);

        task.Update("  New ", " ", TaskItemStatus.Done, new DateOnly(2026, 12, 31), later);

        task.Title.ShouldBe("New");
        task.Description.ShouldBeNull();
        task.Status.ShouldBe(TaskItemStatus.Done);
        task.DueDate.ShouldBe(new DateOnly(2026, 12, 31));
        task.UpdatedAt.ShouldBe(later);
        task.CreatedAt.ShouldBe(Now);
        task.OwnerId.ShouldBe(Owner);
    }

    [Fact]
    public void Update_WithInvalidData_ThrowsAndChangesNothing()
    {
        var task = TaskItem.Create(Owner, "Title", null, TaskItemStatus.ToDo, null, Now);

        Should.Throw<ArgumentException>(() => task.Update(" ", null, TaskItemStatus.Done, null, Now.AddHours(1)));

        task.Title.ShouldBe("Title");
        task.Status.ShouldBe(TaskItemStatus.ToDo);
        task.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Create_WithInvalidData_Throws()
    {
        Should.Throw<ArgumentException>(() => TaskItem.Create(Owner, " ", null, TaskItemStatus.ToDo, null, Now));
        Should.Throw<ArgumentException>(() => TaskItem.Create(Owner, "Title", new string('a', 2001), TaskItemStatus.ToDo, null, Now));
        Should.Throw<ArgumentException>(() => TaskItem.Create(Owner, "Title", null, (TaskItemStatus)42, null, Now));
        Should.Throw<ArgumentException>(() => TaskItem.Create(Guid.Empty, "Title", null, TaskItemStatus.ToDo, null, Now));
    }
}
