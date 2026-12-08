using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users;

public interface IUserRepository
{
    /// <summary>Stores a new user; returns <c>false</c>, storing nothing, when the email is already registered.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);
}
