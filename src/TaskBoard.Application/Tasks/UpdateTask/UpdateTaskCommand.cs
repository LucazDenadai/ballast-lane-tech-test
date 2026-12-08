namespace TaskBoard.Application.Tasks.UpdateTask;

/// <summary>
/// Replaces a task's editable fields. A missing status keeps the current one; changing only the status is how
/// a card moves to another column (ADR-0001).
/// </summary>
public sealed record UpdateTaskCommand(
    Guid Id, Guid OwnerId, string Title, string? Description, string? Status, DateOnly? DueDate);
