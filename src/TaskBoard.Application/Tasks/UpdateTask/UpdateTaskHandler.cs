using TaskBoard.Application.Common;

namespace TaskBoard.Application.Tasks.UpdateTask;

/// <summary>Edits a task or moves it to another column (FR-02).</summary>
public sealed class UpdateTaskHandler(ITaskRepository tasks, TimeProvider timeProvider)
{
    public async Task<Result<TaskView>> HandleAsync(UpdateTaskCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var task = await tasks.FindAsync(command.Id, command.OwnerId, cancellationToken);
        if (task is null)
        {
            return TaskNotFound.Error;
        }

        var now = timeProvider.GetUtcNow();
        var fields = new TaskFieldErrors()
            .Title(command.Title)
            .Description(command.Description)
            .Status(command.Status ?? task.Status.ToString(), out var status);

        // An unchanged due date that is already past does not block other edits (ADR-0001).
        if (command.DueDate != task.DueDate)
        {
            fields.DueDate(command.DueDate, now);
        }

        if (fields.Any)
        {
            return fields.ToError();
        }

        task.Update(command.Title, command.Description, status, command.DueDate, now);
        await tasks.UpdateAsync(task, cancellationToken);

        return TaskView.From(task);
    }
}
