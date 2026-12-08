using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.DeleteTask;

/// <summary>Removes a task from its owner's board (FR-02); returns the deleted id.</summary>
public sealed class DeleteTaskHandler(ITaskRepository tasks)
{
    public async Task<Result<Guid>> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        await tasks.DeleteAsync(id, ownerId, cancellationToken) ? id : TaskNotFound.Error;
}
