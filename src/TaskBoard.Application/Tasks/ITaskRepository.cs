using TaskBoard.Domain.Tasks;

namespace TaskBoard.Application.Tasks;

public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);
}
