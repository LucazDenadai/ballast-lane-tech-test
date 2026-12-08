using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users;

public interface IUserRepository
{
    /// <summary>Stores a new user; returns <c>false</c>, storing nothing, when the email is already registered.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);

    /// <summary>The user with this email, in any letter case and with surrounding spaces; <c>null</c> when there is none.</summary>
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
}
