namespace TaskBoard.Domain.Users;

public sealed class RefreshToken
{
    public const int TokenHashLength = 64;

    public Guid Id { get; }

    public Guid UserId { get; }

    public string TokenHash { get; } = "";

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset ExpiresAt { get; }

    public DateTimeOffset? RevokedAt { get; }

    public Guid? ReplacedById { get; }

    public bool IsActive(DateTimeOffset now) => throw new NotImplementedException();

    public static RefreshToken Create(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) =>
        throw new NotImplementedException();
}
