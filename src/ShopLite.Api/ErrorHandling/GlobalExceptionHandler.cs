using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopLite.Domain;

namespace ShopLite.Api.ErrorHandling;

// Called by UseExceptionHandler() when an endpoint throws.
// Turns exceptions into ProblemDetails responses (RFC 9457).
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Switch expression with type patterns: pick status, title and detail per exception type.
        var (status, title, detail) = exception switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Business rule violated", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found", exception.Message),

            // Two requests raced for the same row and this one lost. The client can simply try again.
            ConcurrencyException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),

            // Thrown by ASP.NET Core itself, e.g. broken JSON or a wrong type in the body.
            // It's the client's mistake, so keep its status (400) instead of turning it into 500.
            BadHttpRequestException badRequest => (badRequest.StatusCode, "Invalid request", badRequest.Message),

            // Unknown errors: show details only in Development. In Production the message
            // or stack trace could leak internals (SQL, file paths, connection names).
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred",
                  environment.IsDevelopment() ? exception.ToString() : null),
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            // Expected errors: a warning without stack trace is enough.
            logger.LogWarning("{ExceptionType} on {Method} {Path}: {Message}",
                exception.GetType().Name, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        }

        httpContext.Response.StatusCode = status;

        // IProblemDetailsService (from AddProblemDetails) writes the JSON body and fills in "type".
        // Returning true means "handled"; false lets the next IExceptionHandler (or the default) try.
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
