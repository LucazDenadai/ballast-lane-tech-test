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
}
