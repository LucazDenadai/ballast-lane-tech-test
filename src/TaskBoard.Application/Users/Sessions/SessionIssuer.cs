using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

using TaskBoard.Domain.Users;

namespace TaskBoard.Application.Users.Sessions;

/// <summary>
/// Issues the pair of tokens of a session (ADR-0004): a short-lived access token and an opaque refresh token.
/// The caller stores <c>Stored</c> (hash only) and hands <c>Tokens</c> to the client.
/// </summary>
public sealed class SessionIssuer(ITokenService tokenService, TimeProvider timeProvider)
{
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    private const int RefreshTokenBytes = 32;

    public (SessionTokens Tokens, RefreshToken Stored) Issue(User user)
    {
        var refreshToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        var stored = RefreshToken.Create(user.Id, Hash(refreshToken), timeProvider.GetUtcNow(), RefreshTokenLifetime);

        return (new SessionTokens(tokenService.CreateAccessToken(user), refreshToken, stored.ExpiresAt), stored);
    }

    /// <summary>SHA-256 is enough here (no salt, no slow hash): the token is 256 random bits, not a guessable password.</summary>
    public static string Hash(string refreshToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
