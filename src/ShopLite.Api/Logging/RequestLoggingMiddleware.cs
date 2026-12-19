using System.Diagnostics;

namespace ShopLite.Api.Logging;

// Logs one line per request: method, path, final status code and duration.
// Convention-based middleware: a constructor taking RequestDelegate (the next step in the pipeline)
// and an InvokeAsync method. Middleware is created once, so only singleton-safe services go in the constructor.
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            // finally: log even if something later in the pipeline throws.
            var elapsed = Stopwatch.GetElapsedTime(start);
            var status = context.Response.StatusCode;

            // Health probes (App Service pings /health often) would drown the real traffic, so keep them at Debug.
            var level = context.Request.Path.StartsWithSegments("/health") ? LogLevel.Debug
                : status >= StatusCodes.Status500InternalServerError ? LogLevel.Error
                : LogLevel.Information;

            // Message template, not string interpolation: each {Name} becomes its own structured field.
            logger.Log(level, "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs:0.0} ms",
                context.Request.Method, context.Request.Path.Value, status, elapsed.TotalMilliseconds);
        }
    }
}
