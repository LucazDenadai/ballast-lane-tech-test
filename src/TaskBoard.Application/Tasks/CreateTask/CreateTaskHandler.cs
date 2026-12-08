using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.CreateTask;

public sealed class CreateTaskHandler(ITaskRepository tasks, TimeProvider timeProvider)
{
    public Task<Result<TaskView>> HandleAsync(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        _ = (tasks, timeProvider, command, cancellationToken);
        return Task.FromResult<Result<TaskView>>(new ConflictError("Not implemented yet."));
    }
}
