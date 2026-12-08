using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users;

/// <summary>In-memory users, with the unique email index of the real table (ADR-0003).</summary>
internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<bool> TryAddAsync(User user, CancellationToken cancellationToken)
    {
        if (Users.Any(existing => existing.Email == user.Email))
        {
            return Task.FromResult(false);
        }

        Users.Add(user);
        return Task.FromResult(true);
    }

    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(Users.SingleOrDefault(user => user.Email == User.NormalizeEmail(email)));

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Users.SingleOrDefault(user => user.Id == id));
}
