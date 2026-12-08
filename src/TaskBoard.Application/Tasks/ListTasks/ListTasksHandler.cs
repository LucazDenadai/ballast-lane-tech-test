namespace TaskBoard.Application.Tasks.ListTasks;

/// <summary>The caller's board (FR-02): only their tasks, in board order.</summary>
public sealed class ListTasksHandler(ITaskRepository tasks)
{
    public async Task<IReadOnlyList<TaskView>> HandleAsync(Guid ownerId, CancellationToken cancellationToken) =>
        [.. (await tasks.ListByOwnerAsync(ownerId, cancellationToken)).Select(TaskView.From)];
}
