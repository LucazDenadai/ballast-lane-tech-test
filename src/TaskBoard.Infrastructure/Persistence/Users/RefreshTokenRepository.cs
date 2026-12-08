using Microsoft.EntityFrameworkCore;

using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Persistence.Users;

public sealed class RefreshTokenRepository(TaskBoardDbContext db) : IRefreshTokenRepository
{
    public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    /// <summary>
    /// One <c>UPDATE ... WHERE id AND revoked_at IS NULL</c>: of two simultaneous refreshes with the same token,
    /// only one updates a row, so a token can never be rotated twice.
    /// </summary>
    public async Task<bool> TryRevokeAsync(
        Guid id, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken) =>
        await db.RefreshTokens
            .Where(token => token.Id == id && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                set => set.SetProperty(token => token.RevokedAt, revokedAt).SetProperty(token => token.ReplacedById, replacedById),
                cancellationToken) == 1;

    public Task RevokeAllAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(token => token.RevokedAt, revokedAt), cancellationToken);
}
