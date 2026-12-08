using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.UpdateTask;

public sealed class UpdateTaskHandler(ITaskRepository tasks, TimeProvider timeProvider)
{
    public Task<Result<TaskView>> HandleAsync(UpdateTaskCommand command, CancellationToken cancellationToken)
    {
        _ = (tasks, timeProvider, command, cancellationToken);
        return Task.FromResult<Result<TaskView>>(new ConflictError("Not implemented yet."));
    }
}
