using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks;

/// <summary>
/// The one answer for a missing task and for another user's task, so task ids reveal nothing (ADR-0001).
/// </summary>
internal static class TaskNotFound
{
    public const string Message = "Task not found.";

    public static NotFoundError Error => new(Message);
}
