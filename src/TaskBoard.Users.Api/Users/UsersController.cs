using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

using TaskBoard.Api.Shared.Results;
using TaskBoard.Application.Users;
using TaskBoard.Application.Users.GetCurrentUser;
using TaskBoard.Application.Users.SignUp;

namespace TaskBoard.Users.Api.Users;

[ApiController]
[Route("users")]
public sealed class UsersController : ControllerBase
{
    /// <summary>The URL to read a user: there is no public <c>/users/{id}</c>, only the authenticated current user.</summary>
    private const string CurrentUserLocation = "/users/me";

    /// <summary>Creates an account (public, ADR-0004).</summary>
    [HttpPost]
    [ProducesResponseType<UserView>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SignUp(
        SignUpRequest request, [FromServices] SignUpHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);

        var command = new SignUpCommand(request.Name ?? "", request.Email ?? "", request.Password ?? "");
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.ToActionResult(this, user => Created(CurrentUserLocation, user));
    }

    /// <summary>The authenticated user (authorized, ADR-0004). The id comes only from the token's <c>sub</c>.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<UserView>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser(
        [FromServices] GetCurrentUserHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return Unauthorized();
        }

        var result = await handler.HandleAsync(userId, cancellationToken);

        return result.ToActionResult(this, Ok);
    }
}
