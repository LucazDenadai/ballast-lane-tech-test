using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.GetTask;

public sealed class GetTaskHandler(ITaskRepository tasks)
{
    /// <summary>The same for a missing task and another user's task, so ids reveal nothing (ADR-0001).</summary>
    public const string NotFound = "Task not found.";

    public async Task<Result<TaskView>> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, ownerId, cancellationToken);

        return task is null ? new NotFoundError(NotFound) : TaskView.From(task);
    }
}
