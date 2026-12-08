using TaskBoard.Application.Common;

namespace TaskBoard.Application.Users.Sessions;

public sealed class RefreshSessionHandler(
    IRefreshTokenRepository refreshTokens, IUserRepository users, SessionIssuer sessionIssuer, TimeProvider timeProvider)
{
    public const string SessionEndedError = "The session has ended. Log in again.";

    public Task<Result<SessionTokens>> HandleAsync(string? refreshToken, CancellationToken cancellationToken) =>
        throw new NotImplementedException($"{refreshTokens}{users}{sessionIssuer}{timeProvider}");
}
