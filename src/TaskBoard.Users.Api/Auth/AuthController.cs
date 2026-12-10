using Microsoft.AspNetCore.Mvc;

using TaskBoard.Api.Shared.Results;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Login;
using TaskBoard.Application.Users.Sessions;

namespace TaskBoard.Users.Api.Auth;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    /// <summary>
    /// Required on the cookie endpoints. A custom header forces a CORS preflight, so a page on another localhost
    /// port (same site, so SameSite=Strict still sends the cookie) cannot trigger refresh or logout (CSRF).
    /// </summary>
    public const string ScriptHeader = "X-TaskBoard-Client";

    /// <summary>Exchanges email and password for an access token; the refresh token goes in a cookie (public, ADR-0004).</summary>
    [HttpPost("login")]
    [ProducesResponseType<AccessToken>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        LoginRequest request, [FromServices] LoginHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);

        var result = await handler.HandleAsync(new LoginCommand(request.Email ?? "", request.Password ?? ""), cancellationToken);

        return result.ToActionResult(this, StartSession);
    }

    /// <summary>Trades the refresh cookie for a new access token and a new cookie (public: the cookie is the credential).</summary>
    [HttpPost("refresh")]
    [ProducesResponseType<AccessToken>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Refresh(
        [FromServices] RefreshSessionHandler handler, [FromHeader(Name = ScriptHeader)] string? client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (client is null)
        {
            return MissingScriptHeader();
        }

        var result = await handler.HandleAsync(RefreshCookie.Read(Request), cancellationToken);
        if (!result.IsSuccess)
        {
            RefreshCookie.Clear(Response);
        }

        return result.ToActionResult(this, StartSession);
    }

    /// <summary>Ends the session: revokes the refresh token and clears the cookie. Always 204.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Logout(
        [FromServices] LogoutHandler handler, [FromHeader(Name = ScriptHeader)] string? client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (client is null)
        {
            return MissingScriptHeader();
        }

        await handler.HandleAsync(RefreshCookie.Read(Request), cancellationToken);
        RefreshCookie.Clear(Response);
        return NoContent();
    }

    private ObjectResult MissingScriptHeader() =>
        Problem(statusCode: StatusCodes.Status403Forbidden, detail: $"The {ScriptHeader} header is required.");

    private OkObjectResult StartSession(SessionTokens tokens)
    {
        RefreshCookie.Write(Response, tokens);
        return Ok(tokens.AccessToken);
    }
}
