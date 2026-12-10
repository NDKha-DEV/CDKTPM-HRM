using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hrm.Host.Middleware;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var response = exception switch
        {
            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Not Found",
                "The requested resource was not found."),
            ArgumentException => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                exception.Message),
            InvalidOperationException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 or 547 } } => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "The request conflicts with existing data or a database constraint."),
            _ => (0, string.Empty, string.Empty)
        };

        if (response.Item1 == 0)
        {
            return false;
        }

        logger.LogWarning(
            exception,
            "Handled API exception with status {StatusCode}.",
            response.Item1);

        httpContext.Response.StatusCode = response.Item1;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = response.Item1,
            Title = response.Item2,
            Detail = response.Item3,
            Instance = httpContext.Request.Path
        }, cancellationToken);

        return true;
    }
}
