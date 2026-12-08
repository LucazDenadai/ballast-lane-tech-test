using TaskBoard.Application.Users.Sessions;

namespace TaskBoard.Users.Api.Auth;

/// <summary>
/// The refresh token's only transport (ADR-0004): HttpOnly so scripts never read it, Secure, SameSite=Strict so
/// no other site can send it, and scoped to <c>/auth</c> so it travels with refresh and logout only.
/// </summary>
public static class RefreshCookie
{
    public const string Name = "taskboard_refresh";

    private const string Path = "/auth";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, SessionTokens tokens) =>
        response.Cookies.Append(Name, tokens.RefreshToken, Options(tokens.RefreshTokenExpiresAt));

    public static void Clear(HttpResponse response) => response.Cookies.Delete(Name, Options(expires: null));

    private static CookieOptions Options(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
        IsEssential = true,
    };
}
