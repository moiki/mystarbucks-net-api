using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Starbucks.Application.Common;

namespace Starbucks.Api.Infrastructure;

internal sealed class ValidationExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validationException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        var isDevelopment = environment.IsDevelopment();

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Detail = isDevelopment
                ? "[Development] One or more validation errors occurred."
                : "One or more validation errors occurred.",
            Instance = httpContext.Request.Path
        };

        if (isDevelopment)
        {
            problemDetails.Extensions["environment"] = environment.EnvironmentName;
        }

        problemDetails.Extensions["errors"] = validationException.Errors;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }
}
