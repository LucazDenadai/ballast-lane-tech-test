using TaskBoard.Application.Common;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tasks.CreateTask;

/// <summary>Adds a task to its owner's board (FR-02).</summary>
public sealed class CreateTaskHandler(ITaskRepository tasks, TimeProvider timeProvider)
{
    public async Task<Result<TaskView>> HandleAsync(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = timeProvider.GetUtcNow();
        var fields = new TaskFieldErrors()
            .Title(command.Title)
            .Description(command.Description)
            .Status(command.Status, out var status)
            .DueDate(command.DueDate, now);

        if (fields.Any)
        {
            return fields.ToError();
        }

        var task = TaskItem.Create(command.OwnerId, command.Title, command.Description, status, command.DueDate, now);
        await tasks.AddAsync(task, cancellationToken);

        return TaskView.From(task);
    }
}
