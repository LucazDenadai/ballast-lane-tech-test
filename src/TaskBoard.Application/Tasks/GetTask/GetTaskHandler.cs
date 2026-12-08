using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.GetTask;

public sealed class GetTaskHandler(ITaskRepository tasks)
{
    public async Task<Result<TaskView>> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, ownerId, cancellationToken);

        return task is null ? TaskNotFound.Error : TaskView.From(task);
    }
}
