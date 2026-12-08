using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken);

    /// <summary>The token with this hash in any state, so a reused (revoked) token can be detected; <c>null</c> when unknown.</summary>
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Revokes the token only if nobody revoked it yet; <c>false</c> when it was already revoked.</summary>
    Task<bool> TryRevokeAsync(Guid id, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken);

    /// <summary>Revokes every token of the user that is not revoked yet (reuse detection, ADR-0004).</summary>
    Task RevokeAllAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken);
}
