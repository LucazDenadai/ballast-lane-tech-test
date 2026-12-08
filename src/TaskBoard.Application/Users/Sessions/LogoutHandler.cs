namespace TaskBoard.Application.Users.Sessions;

/// <summary>Ends a session by revoking its refresh token (ADR-0004). Unknown or missing tokens are ignored: logout always succeeds.</summary>
public sealed class LogoutHandler(IRefreshTokenRepository refreshTokens, TimeProvider timeProvider)
{
    public async Task HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        var presented = await refreshTokens.FindByHashAsync(SessionIssuer.Hash(refreshToken), cancellationToken);
        if (presented is not null)
        {
            await refreshTokens.TryRevokeAsync(presented.Id, timeProvider.GetUtcNow(), null, cancellationToken);
        }
    }
}
