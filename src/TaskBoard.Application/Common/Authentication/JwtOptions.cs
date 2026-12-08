namespace TaskBoard.Application.Common.Authentication;

/// <summary>
/// The access token contract shared by the Users API, which issues tokens, and both APIs, which validate them
/// (ADR-0004). Bound from the <c>Jwt</c> configuration section; only the signing key differs per environment.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 needs a key of at least 256 bits.</summary>
    public const int MinSigningKeyBytes = 32;

    public string Issuer { get; init; } = "taskboard-users-api";

    public string Audience { get; init; } = "taskboard";

    public string SigningKey { get; init; } = "";

    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(15);
}
