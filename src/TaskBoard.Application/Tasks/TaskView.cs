using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tasks;

/// <summary>A task as clients see it; the status is its name (<c>ToDo</c>, <c>InProgress</c>, <c>Done</c>).</summary>
public sealed record TaskView(
    Guid Id, string Title, string? Description, string Status, DateOnly? DueDate, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static TaskView From(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return new TaskView(
            task.Id, task.Title, task.Description, task.Status.ToString(), task.DueDate, task.CreatedAt, task.UpdatedAt);
    }
}
