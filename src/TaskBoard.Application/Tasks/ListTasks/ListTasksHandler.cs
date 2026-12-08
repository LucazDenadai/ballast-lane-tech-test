namespace TaskBoard.Application.Tasks.ListTasks;

public sealed class ListTasksHandler(ITaskRepository tasks)
{
    public Task<IReadOnlyList<TaskView>> HandleAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        _ = (tasks, ownerId, cancellationToken);
        return Task.FromResult<IReadOnlyList<TaskView>>([]);
    }
}
