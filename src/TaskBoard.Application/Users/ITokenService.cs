using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users;

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
