using Microsoft.AspNetCore.Mvc;

namespace TaskBoard.Users.Api.Auth;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    [HttpPost("login")]
    public IActionResult Login(LoginRequest request) => StatusCode(StatusCodes.Status501NotImplemented);
}
