using TaskBoard.Application.Common;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tasks;

/// <summary>
/// Collects every invalid task field, keyed by its request name, so create and update report the same messages.
/// </summary>
internal sealed class TaskFieldErrors
{
    public static readonly string TitleError = $"Enter a title, up to {TaskItem.TitleMaxLength} characters.";
    public static readonly string DescriptionError = $"Use up to {TaskItem.DescriptionMaxLength} characters.";
    public static readonly string StatusError = $"Use one of: {string.Join(", ", Enum.GetNames<TaskItemStatus>())}.";
    public const string DueDateError = "The due date cannot be earlier than today.";

    private readonly Dictionary<string, string[]> _fields = [];

    public bool Any => _fields.Count > 0;

    public TaskFieldErrors Title(string title) => AddIf(!TaskItem.IsValidTitle(title), "title", TitleError);

    public TaskFieldErrors Description(string? description) =>
        AddIf(!TaskItem.IsValidDescription(description), "description", DescriptionError);

    /// <summary>No status means <c>ToDo</c>; otherwise only the exact names are accepted (not numbers, not other casing).</summary>
    public TaskFieldErrors Status(string? status, out TaskItemStatus parsed)
    {
        parsed = TaskItemStatus.ToDo;
        var valid = status is null
            || (Enum.GetNames<TaskItemStatus>().Contains(status) && Enum.TryParse(status, out parsed));

        return AddIf(!valid, "status", StatusError);
    }

    /// <summary>"Today" is the UTC date of <paramref name="now"/>: the API has no user time zone.</summary>
    public TaskFieldErrors DueDate(DateOnly? dueDate, DateTimeOffset now) =>
        AddIf(dueDate < DateOnly.FromDateTime(now.UtcDateTime), "dueDate", DueDateError);

    public ValidationError ToError() => new(_fields);

    private TaskFieldErrors AddIf(bool invalid, string field, string error)
    {
        if (invalid)
        {
            _fields[field] = [error];
        }

        return this;
    }
}
