namespace TaskBoard.Tasks.Api.Tasks;

/// <summary>
/// The body of create and update. It has no owner field on purpose: the owner is always the caller (ADR-0001),
/// so an <c>ownerId</c> sent by a client is simply ignored.
/// </summary>
public sealed record TaskRequest(string? Title, string? Description, string? Status, DateOnly? DueDate);
