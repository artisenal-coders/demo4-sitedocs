using Microsoft.AspNetCore.Mvc;
using SiteDocs.Application.Common;

namespace SiteDocs.Api.Controllers;

/// <summary>One place maps application errors to HTTP (DRY). Controllers never pick status codes for failures.</summary>
internal static class ResultHttpExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller, Func<T, IActionResult> onSuccess)
        => result.Error is { } error ? controller.ToProblem(error) : onSuccess(result.Value!);

    public static IActionResult ToProblem(this ControllerBase controller, AppError error)
    {
        if (error.Kind == ErrorKind.Validation)
        {
            controller.ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
            return controller.ValidationProblem(controller.ModelState);
        }

        var (status, title) = error.Kind switch
        {
            ErrorKind.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ErrorKind.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Error"),
        };
        return controller.Problem(statusCode: status, title: title, detail: error.Message);
    }
}
