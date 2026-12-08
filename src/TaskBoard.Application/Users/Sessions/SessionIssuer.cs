using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users.Sessions;

public sealed class SessionIssuer(ITokenService tokenService, TimeProvider timeProvider)
{
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    public (SessionTokens Tokens, RefreshToken Stored) Issue(User user) =>
        throw new NotImplementedException($"{tokenService}{timeProvider}{user}");

    public static string Hash(string refreshToken) => throw new NotImplementedException(refreshToken);
}
