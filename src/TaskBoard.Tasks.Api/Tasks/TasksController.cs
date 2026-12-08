using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskBoard.Tasks.Api.Tasks;

[ApiController]
[Authorize]
[Route("tasks")]
public sealed class TasksController : ControllerBase
{
    [HttpPost]
    public IActionResult Create(CreateTaskRequest request) => StatusCode(StatusCodes.Status501NotImplemented);
}
