using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.DeleteTask;

public sealed class DeleteTaskHandler(ITaskRepository tasks)
{
    public Task<Result<Guid>> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        _ = (tasks, id, ownerId, cancellationToken);
        return Task.FromResult<Result<Guid>>(new ConflictError("Not implemented yet."));
    }
}
