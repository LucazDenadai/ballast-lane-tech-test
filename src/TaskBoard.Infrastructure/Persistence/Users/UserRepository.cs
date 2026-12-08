using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Users;

public sealed class UserRepository(TaskBoardDbContext db) : IUserRepository
{
    public Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        _ = db;
        return Task.FromResult(false);
    }
}
