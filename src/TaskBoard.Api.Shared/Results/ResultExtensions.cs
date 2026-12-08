using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TaskBoard.Application.Common;

namespace TaskBoard.Api.Shared.Results;

/// <summary>Translates a use-case result to HTTP, following the REST conventions of ADR-0002.</summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this Result<T> result, ControllerBase controller, Func<T, IActionResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(onSuccess);

        return result.Error switch
        {
            null => onSuccess(result.Value),
            ValidationError error => controller.ValidationProblem(new ValidationProblemDetails(error.Fields.ToDictionary())),
            NotFoundError error => controller.Problem(error.Message, statusCode: StatusCodes.Status404NotFound),
            ConflictError error => controller.Problem(error.Message, statusCode: StatusCodes.Status409Conflict),
            UnauthorizedError error => controller.Problem(error.Message, statusCode: StatusCodes.Status401Unauthorized),
            var error => throw new InvalidOperationException($"No HTTP mapping for {error.GetType().Name}."),
        };
    }
}
