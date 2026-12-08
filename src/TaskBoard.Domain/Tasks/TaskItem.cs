namespace TaskBoard.Domain.Tasks;

/// <summary>A task on its owner's board (ADR-0001). Called <c>TaskItem</c> because <c>Task</c> is taken by .NET.</summary>
public sealed class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    private TaskItem(
        Guid id, Guid ownerId, string title, string? description, TaskItemStatus status, DateOnly? dueDate,
        DateTimeOffset createdAt, DateTimeOffset updatedAt)
    {
        Id = id;
        OwnerId = ownerId;
        Title = title;
        Description = description;
        Status = status;
        DueDate = dueDate;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public Guid Id { get; }

    public Guid OwnerId { get; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public TaskItemStatus Status { get; private set; }

    public DateOnly? DueDate { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static bool IsValidTitle(string title) => throw new NotImplementedException();

    public static bool IsValidDescription(string? description) => throw new NotImplementedException();

    public static TaskItem Create(
        Guid ownerId, string title, string? description, TaskItemStatus status, DateOnly? dueDate, DateTimeOffset now) =>
        new(Guid.Empty, ownerId, title, description, status, dueDate, now, now);
}
