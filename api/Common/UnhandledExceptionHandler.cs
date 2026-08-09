using Microsoft.AspNetCore.Diagnostics;
using ProjectTracker.Api.Contracts;

namespace ProjectTracker.Api.Common;

/// <summary>
/// Last line of defence: logs the failure and returns a 500 in the API's own
/// message shape instead of an empty body or an HTML error page.
/// </summary>
public sealed class UnhandledExceptionHandler(ILogger<UnhandledExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "Unhandled exception while processing {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            new MessageResponse("An unexpected error occurred."),
            cancellationToken);

        return true;
    }
}
