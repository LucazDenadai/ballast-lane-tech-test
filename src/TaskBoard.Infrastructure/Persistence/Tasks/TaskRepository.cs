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

    public Task<IReadOnlyList<TaskItem>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TaskItem>>([]);

    public Task<TaskItem?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult<TaskItem?>(null);
}
