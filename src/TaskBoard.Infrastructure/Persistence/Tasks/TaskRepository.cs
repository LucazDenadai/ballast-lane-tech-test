using Microsoft.EntityFrameworkCore;

using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Infrastructure.Persistence.Tasks;

public sealed class TaskRepository(TaskBoardDbContext db) : ITaskRepository
{
    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.Tasks.AsNoTracking()
            .Where(task => task.OwnerId == ownerId)
            .OrderBy(task => task.DueDate == null)
            .ThenBy(task => task.DueDate)
            .ThenBy(task => task.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<TaskItem?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        db.Tasks.SingleOrDefaultAsync(task => task.Id == id && task.OwnerId == ownerId, cancellationToken);

    /// <summary>The task is tracked since <see cref="FindAsync"/>, so saving writes only the changed columns.</summary>
    public Task UpdateAsync(TaskItem task, CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    /// <summary>One <c>DELETE ... WHERE id AND owner_id</c>: no read first, and no way to touch someone else's task.</summary>
    public async Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        await db.Tasks.Where(task => task.Id == id && task.OwnerId == ownerId).ExecuteDeleteAsync(cancellationToken) > 0;
}
