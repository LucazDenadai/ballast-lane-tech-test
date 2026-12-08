namespace TaskBoard.Application.Users.Sessions;

/// <summary>What a login or a refresh hands back (ADR-0004). The refresh token is the secret itself; only its hash is stored.</summary>
public sealed record SessionTokens(AccessToken AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
