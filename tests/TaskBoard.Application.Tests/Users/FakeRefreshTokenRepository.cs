using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Tests.Users;

/// <summary>In-memory refresh tokens with the "revoke only once" rule of the real repository.</summary>
internal sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    public List<RefreshToken> Tokens { get; } = [];

    /// <summary>Revocations by token id: when, and which token replaced it.</summary>
    public Dictionary<Guid, (DateTimeOffset At, Guid? ReplacedById)> Revoked { get; } = [];

    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        Tokens.Add(token);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Tokens.SingleOrDefault(token => token.TokenHash == tokenHash));

    public Task<bool> TryRevokeAsync(Guid id, DateTimeOffset revokedAt, Guid? replacedById, CancellationToken cancellationToken) =>
        Task.FromResult(Tokens.Any(token => token.Id == id) && Revoked.TryAdd(id, (revokedAt, replacedById)));

    public Task RevokeAllAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
    {
        foreach (var token in Tokens.Where(token => token.UserId == userId))
        {
            Revoked.TryAdd(token.Id, (revokedAt, null));
        }

        return Task.CompletedTask;
    }
}
