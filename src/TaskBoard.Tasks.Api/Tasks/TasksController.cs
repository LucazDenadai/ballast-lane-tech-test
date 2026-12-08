using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TaskBoard.Api.Shared.Authentication;
using TaskBoard.Api.Shared.Results;
using TaskBoard.Application.Tasks;
using TaskBoard.Application.Tasks.CreateTask;
using TaskBoard.Application.Tasks.DeleteTask;
using TaskBoard.Application.Tasks.GetTask;
using TaskBoard.Application.Tasks.ListTasks;
using TaskBoard.Application.Tasks.UpdateTask;

namespace TaskBoard.Tasks.Api.Tasks;

/// <summary>The caller's board. Every endpoint needs an access token (ADR-0004).</summary>
[ApiController]
[Authorize]
[Route("tasks")]
public sealed class TasksController : ControllerBase
{
    /// <summary>The caller's tasks in board order: due date (earliest first, none last), then creation date.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TaskView>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromServices] ListTasksHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return User.GetUserId() is { } ownerId
            ? Ok(await handler.HandleAsync(ownerId, cancellationToken))
            : Unauthorized();
    }

    /// <summary>One of the caller's tasks; another user's task is a 404, like a missing one (ADR-0001).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<TaskView>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(Guid id, [FromServices] GetTaskHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (User.GetUserId() is not { } ownerId)
        {
            return Unauthorized();
        }

        var result = await handler.HandleAsync(id, ownerId, cancellationToken);

        return result.ToActionResult(this, Ok);
    }

    [HttpPost]
    [ProducesResponseType<TaskView>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        TaskRequest request, [FromServices] CreateTaskHandler handler, CancellationToken cancellationToken)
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

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Delete(Guid id, [FromServices] DeleteTaskHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (User.GetUserId() is not { } ownerId)
        {
            return Unauthorized();
        }

        var result = await handler.HandleAsync(id, ownerId, cancellationToken);

        return result.ToActionResult(this, _ => NoContent());
    }

    /// <summary>Edits a task; changing only its status moves it to another column.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<TaskView>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(
        Guid id, TaskRequest request, [FromServices] UpdateTaskHandler handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(handler);

        if (User.GetUserId() is not { } ownerId)
        {
            return Unauthorized();
        }

        var command = new UpdateTaskCommand(id, ownerId, request.Title ?? "", request.Description, request.Status, request.DueDate);
        var result = await handler.HandleAsync(command, cancellationToken);

        return result.ToActionResult(this, Ok);
    }
}
