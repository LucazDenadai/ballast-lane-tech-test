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
    public async Task<IActionResult> Refresh([FromServices] RefreshSessionHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);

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
    public async Task<IActionResult> Logout([FromServices] LogoutHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);

        await handler.HandleAsync(RefreshCookie.Read(Request), cancellationToken);
        RefreshCookie.Clear(Response);
        return NoContent();
    }

    private OkObjectResult StartSession(SessionTokens tokens)
    {
        RefreshCookie.Write(Response, tokens);
        return Ok(tokens.AccessToken);
    }
}
