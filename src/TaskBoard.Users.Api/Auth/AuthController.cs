using Microsoft.AspNetCore.Mvc;

using TaskBoard.Api.Shared.Results;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.Login;

namespace TaskBoard.Users.Api.Auth;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    /// <summary>Exchanges email and password for an access token (public, ADR-0004).</summary>
    [HttpPost("login")]
    [ProducesResponseType<AccessToken>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        LoginRequest request, [FromServices] LoginHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);

        var result = await handler.HandleAsync(new LoginCommand(request.Email ?? "", request.Password ?? ""), cancellationToken);

        // The refresh token is not in the body: #101 moves it into an HttpOnly cookie.
        return result.ToActionResult(this, tokens => Ok(tokens.AccessToken));
    }
}
