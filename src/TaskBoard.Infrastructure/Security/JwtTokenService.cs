using System.Security.Claims;
using System.Text;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using TaskBoard.Application.Common.Authentication;
using TaskBoard.Application.Users;
using TaskBoard.Domain.Users;

namespace TaskBoard.Infrastructure.Security;

/// <summary>Issues the access tokens of ADR-0004: HS256, 15 minutes, claims <c>sub</c>, <c>email</c>, <c>name</c>, <c>jti</c>.</summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;
    private readonly TimeProvider _timeProvider;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _timeProvider = timeProvider;

        var key = Encoding.UTF8.GetBytes(_options.SigningKey);
        if (key.Length < JwtOptions.MinSigningKeyBytes)
        {
            throw new OptionsValidationException(
                JwtOptions.SectionName, typeof(JwtOptions), [$"Jwt:SigningKey must have at least {JwtOptions.MinSigningKeyBytes} bytes."]);
        }

        _signingCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = _timeProvider.GetUtcNow();
        var expiresAt = now + _options.AccessTokenLifetime;

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _signingCredentials,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.Name),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            ]),
        });

        return new AccessToken(token, expiresAt);
    }
}
