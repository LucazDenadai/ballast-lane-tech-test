using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tasks;

/// <summary>Every read is scoped to one owner, so another user's task is indistinguishable from a missing one (ADR-0001).</summary>
public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>The owner's tasks in board order: due date (earliest first, none last), then creation date.</summary>
    Task<IReadOnlyList<TaskItem>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>The task, or <c>null</c> when it does not exist or belongs to someone else.</summary>
    Task<TaskItem?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Saves the changes made to a task returned by <see cref="FindAsync"/>.</summary>
    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>Deletes the owner's task; <c>false</c> when it does not exist or belongs to someone else.</summary>
    Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);
}
