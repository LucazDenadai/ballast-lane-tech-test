using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.GetTask;

public sealed class GetTaskHandler(ITaskRepository tasks)
{
    public const string NotFound = "Task not found.";

    public Task<Result<TaskView>> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        _ = (tasks, id, ownerId, cancellationToken);
        return Task.FromResult<Result<TaskView>>(new ConflictError("Not implemented yet."));
    }
}
