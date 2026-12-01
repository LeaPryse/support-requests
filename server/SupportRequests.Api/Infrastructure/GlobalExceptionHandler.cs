using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace SupportRequests.Api.Infrastructure;

/// <summary>
/// Maps unhandled exceptions to RFC 7807 ProblemDetails:
/// NotFoundException -> 404, ConflictException -> 409, ValidationException/ArgumentException/
/// BadHttpRequestException -> 400, anything else -> 500. Exception details (message) are only
/// exposed for 500 in Development; stack traces are never written to the response.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, "Not Found", e.Message),
            ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Message),
            ValidationException e => (StatusCodes.Status400BadRequest, "Bad Request", e.Message),
            ArgumentException e => (StatusCodes.Status400BadRequest, "Bad Request", e.Message),
            BadHttpRequestException e => (e.StatusCode, "Bad Request", e.Message),
            _ => (StatusCodes.Status500InternalServerError,
                "An unexpected error occurred.",
                environment.IsDevelopment() ? exception.Message : null),
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Request failed with {Status}: {Message}", status, exception.Message);
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
            },
        });
    }
}
