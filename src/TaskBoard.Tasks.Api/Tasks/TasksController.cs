using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskBoard.Api.Shared.Authentication;
using TaskBoard.Api.Shared.Results;
using TaskBoard.Application.Tasks;
using TaskBoard.Application.Tasks.CreateTask;

namespace TaskBoard.Tasks.Api.Tasks;

/// <summary>The caller's board. Every endpoint needs an access token (ADR-0004).</summary>
[ApiController]
[Authorize]
[Route("tasks")]
public sealed class TasksController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TaskView>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        CreateTaskRequest request, [FromServices] CreateTaskHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);

        if (User.GetUserId() is not { } ownerId)
        {
            return Unauthorized();
        }

        var command = new CreateTaskCommand(ownerId, request.Title ?? "", request.Description, request.Status, request.DueDate);
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.ToActionResult(this, task => Created($"/tasks/{task.Id}", task));
    }
}
