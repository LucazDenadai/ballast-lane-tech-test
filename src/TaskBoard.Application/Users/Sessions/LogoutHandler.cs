namespace TaskBoard.Application.Users.Sessions;

public sealed class LogoutHandler(IRefreshTokenRepository refreshTokens, TimeProvider timeProvider)
{
    public Task HandleAsync(string? refreshToken, CancellationToken cancellationToken) =>
        throw new NotImplementedException($"{refreshTokens}{timeProvider}");
}
