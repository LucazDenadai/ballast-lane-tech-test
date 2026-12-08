using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Users;

public sealed class RefreshTokenRepository(TaskBoardDbContext db) : IRefreshTokenRepository
{
    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken) => throw new NotImplementedException(db.ToString());

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<bool> TryRevokeAsync(Guid id, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task RevokeAllAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
