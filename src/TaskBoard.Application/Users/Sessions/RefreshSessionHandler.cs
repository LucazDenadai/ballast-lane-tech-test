using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.Sessions;

/// <summary>
/// Trades a refresh token for a new pair and revokes the old one (rotation, ADR-0004). A token that was already
/// revoked means two parties hold it, so every session of that user is revoked (reuse detection).
/// </summary>
public sealed class RefreshSessionHandler(
    IRefreshTokenRepository refreshTokens, IUserRepository users, SessionIssuer sessionIssuer, TimeProvider timeProvider)
{
    /// <summary>One message for every failure, so the response does not reveal why a token was refused.</summary>
    public const string SessionEndedError = "The session has ended. Log in again.";

    public async Task<Result<SessionTokens>> HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return new UnauthorizedError(SessionEndedError);
        }

        var now = timeProvider.GetUtcNow();
        var presented = await refreshTokens.FindByHashAsync(SessionIssuer.Hash(refreshToken), cancellationToken);
        if (presented is null || now >= presented.ExpiresAt)
        {
            return new UnauthorizedError(SessionEndedError);
        }

        var user = await users.FindByIdAsync(presented.UserId, cancellationToken);
        if (user is null)
        {
            return new UnauthorizedError(SessionEndedError);
        }

        // The atomic revoke decides: of two refreshes with the same token, only one gets a new pair.
        var (tokens, replacement) = sessionIssuer.Issue(user);
        if (!await refreshTokens.TryRevokeAsync(presented.Id, now, replacement.Id, cancellationToken))
        {
            await refreshTokens.RevokeAllAsync(presented.UserId, now, cancellationToken);
            return new UnauthorizedError(SessionEndedError);
        }

        await refreshTokens.AddAsync(replacement, cancellationToken);
        return tokens;
    }
}
