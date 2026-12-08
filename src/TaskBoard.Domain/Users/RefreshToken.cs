namespace TaskBoard.Domain.Users;

/// <summary>
/// A login session that can mint new access tokens (ADR-0004). Only the SHA-256 hash of the secret is kept.
/// Revocation is a single atomic database update (see the repository), so the entity has no revoke method.
/// </summary>
public sealed class RefreshToken
{
    /// <summary>SHA-256 as lower-case hex.</summary>
    public const int TokenHashLength = 64;

    private RefreshToken(Guid id, Guid userId, string tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public string TokenHash { get; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset ExpiresAt { get; }

    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>The token issued when this one was rotated; set together with <see cref="RevokedAt"/>.</summary>
    public Guid? ReplacedById { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public static RefreshToken Create(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A refresh token needs a user.", nameof(userId));
        }

        ArgumentNullException.ThrowIfNull(tokenHash);
        if (tokenHash.Length != TokenHashLength || !tokenHash.All(char.IsAsciiHexDigitLower))
        {
            // Lower case only: lookups and the unique index compare case-sensitively.
            throw new ArgumentException("Expected a SHA-256 hash in lower-case hex.", nameof(tokenHash));
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

        return new RefreshToken(Guid.CreateVersion7(), userId, tokenHash, now, now + lifetime);
    }
}
