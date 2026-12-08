using Microsoft.Extensions.Options;

using TaskBoard.Application.Common.Authentication;
using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Security;

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    public AccessToken CreateAccessToken(User user)
    {
        _ = (options, timeProvider, user);
        return new AccessToken("", DateTimeOffset.MinValue);
    }
}
