using TaskBoard.Application.Tasks;
using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tests.Tasks;

internal sealed class FakeTaskRepository : ITaskRepository
{
    public List<TaskItem> Tasks { get; } = [];

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        Tasks.Add(task);
        return Task.CompletedTask;
    }

    /// <summary>Keeps insertion order: the board order is the real repository's job and is tested there.</summary>
    public Task<IReadOnlyList<TaskItem>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TaskItem>>([.. Tasks.Where(task => task.OwnerId == ownerId)]);

    public Task<TaskItem?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(Tasks.SingleOrDefault(task => task.Id == id && task.OwnerId == ownerId));

    public List<TaskItem> Updated { get; } = [];

    public Task UpdateAsync(TaskItem task, CancellationToken cancellationToken)
    {
        Updated.Add(task);
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult(Tasks.RemoveAll(task => task.Id == id && task.OwnerId == ownerId) > 0);
}
