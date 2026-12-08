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

    public static bool IsValidTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return title.Trim().Length is > 0 and <= TitleMaxLength;
    }

    public static bool IsValidDescription(string? description) =>
        description is null || description.Length <= DescriptionMaxLength;

    /// <summary>
    /// Creates a task. The due date rule ("not before today") needs a clock and lives in the use case;
    /// the entity only guards the invariants that need nothing else.
    /// </summary>
    public static TaskItem Create(
        Guid ownerId, string title, string? description, TaskItemStatus status, DateOnly? dueDate, DateTimeOffset now)
    {
        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException("A task needs an owner.", nameof(ownerId));
        }

        Guard(title, description, status);

        return new TaskItem(Guid.CreateVersion7(), ownerId, title.Trim(), Normalize(description), status, dueDate, now, now);
    }

    /// <summary>Replaces the editable fields, keeping the invariants, and refreshes <see cref="UpdatedAt"/>.</summary>
    public void Update(string title, string? description, TaskItemStatus status, DateOnly? dueDate, DateTimeOffset now)
    {
        Guard(title, description, status);

        Title = title.Trim();
        Description = Normalize(description);
        Status = status;
        DueDate = dueDate;
        UpdatedAt = now;
    }

    private static void Guard(string title, string? description, TaskItemStatus status)
    {
        if (!IsValidTitle(title))
        {
            throw new ArgumentException("The title is not valid.", nameof(title));
        }

        if (!IsValidDescription(description))
        {
            throw new ArgumentException("The description is too long.", nameof(description));
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentException("The status is not valid.", nameof(status));
        }
    }

    private static string? Normalize(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description;
}
