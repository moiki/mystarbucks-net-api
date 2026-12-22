using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Starbucks.Api.Infrastructure;

/// <summary>
/// Last line of defense: catches unexpected exceptions only.
/// Expected business failures flow as results/explicit HTTP responses.
/// </summary>
internal sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "Unhandled exception on {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        var isDevelopment = environment.IsDevelopment();

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "internal_server_error",
            Detail = isDevelopment
                ? $"[{environment.EnvironmentName}] {exception.Message}"
                : "An unexpected error occurred. Please try again later.",
            Instance = httpContext.Request.Path
        };

        if (isDevelopment)
        {
            problemDetails.Extensions["environment"] = environment.EnvironmentName;
        }

        httpContext.Response.StatusCode = problemDetails.Status.Value;

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
