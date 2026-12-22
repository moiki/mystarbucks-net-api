using Microsoft.AspNetCore.Mvc;
using Starbucks.Application.Common.Results;

namespace Starbucks.Api.Infrastructure;

internal static class ResultExtensions
{
    /// <summary>Maps a domain/application Error to an RFC 9457 ProblemDetails HTTP response.</summary>
    public static IResult ToProblem(this Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(
            title: error.Code,
            detail: error.Message,
            statusCode: statusCode);
    }

    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.Match(Results.Ok, error => error.ToProblem());

    public static IResult ToHttpResult(this Result result) =>
        result.IsFailure ? result.Error.ToProblem() : Results.NoContent();

    public static ActionResult<T> ToActionResult<T>(this Result<T> result, ControllerBase controller) =>
        result.Match<ActionResult<T>>(value => controller.Ok(value), error => error.ToActionResult(controller));

    public static IActionResult ToActionResult(this Result result, ControllerBase controller) =>
        result.IsFailure ? result.Error.ToActionResult(controller) : controller.NoContent();

    public static ActionResult ToActionResult(this Error error, ControllerBase controller)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = error.Code,
            Detail = error.Message,
            Instance = controller.HttpContext.Request.Path
        };

        return controller.StatusCode(statusCode, problemDetails);
    }
}
