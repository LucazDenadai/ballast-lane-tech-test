using Microsoft.AspNetCore.Mvc;

using TaskBoard.Application.Users.SignUp;

namespace TaskBoard.Users.Api.Users;

[ApiController]
[Route("users")]
public sealed class UsersController : ControllerBase
{
    [HttpPost]
    public Task<IActionResult> SignUp(SignUpRequest request, [FromServices] SignUpHandler handler, CancellationToken cancellationToken)
    {
        _ = (request, handler, cancellationToken);
        return Task.FromResult<IActionResult>(StatusCode(StatusCodes.Status501NotImplemented));
    }
}
