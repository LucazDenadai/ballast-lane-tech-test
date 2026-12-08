using Microsoft.AspNetCore.Mvc;

using TaskBoard.Api.Shared.Results;
using TaskBoard.Application.Users;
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

    [HttpGet("me")]
    public IActionResult GetCurrentUser() => StatusCode(StatusCodes.Status501NotImplemented);
}
