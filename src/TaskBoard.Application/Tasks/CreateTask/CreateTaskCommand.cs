namespace TaskBoard.Application.Tasks.CreateTask;

/// <summary>The owner always comes from the access token, never from the request body (ADR-0001).</summary>
public sealed record CreateTaskCommand(Guid OwnerId, string Title, string? Description, string? Status, DateOnly? DueDate);
