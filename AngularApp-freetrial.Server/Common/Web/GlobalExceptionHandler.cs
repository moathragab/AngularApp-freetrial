using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AngularApp_freetrial.Server.Common.Web;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Handled domain/database error ({StatusCode}) on {Method} {Path}",
                statusCode, httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private (int StatusCode, string Title, string Detail) MapException(Exception exception) => exception switch
    {
        ArgumentException argEx => (
            StatusCodes.Status400BadRequest,
            "Invalid request argument.",
            argEx.Message),

        InvalidOperationException opEx => (
            StatusCodes.Status409Conflict,
            "Operation cannot be completed in the current state.",
            opEx.Message),

        DbUpdateConcurrencyException => (
            StatusCodes.Status409Conflict,
            "Concurrency conflict.",
            "The record was modified by another request. Reload the latest data and try again."),

        DbUpdateException { InnerException: PostgresException pgEx } => MapPostgresException(pgEx),

        _ => (
            StatusCodes.Status500InternalServerError,
            "An unexpected error occurred.",
            environment.IsDevelopment() ? exception.Message : "Please try again later.")
    };

    private static (int StatusCode, string Title, string Detail) MapPostgresException(PostgresException pgEx) =>
        pgEx.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => (
                StatusCodes.Status409Conflict,
                "Duplicate value conflict.",
                $"A record with the same unique value already exists ({pgEx.ConstraintName})."),

            PostgresErrorCodes.ForeignKeyViolation => (
                StatusCodes.Status409Conflict,
                "Related record constraint violation.",
                $"Cannot complete operation because a related record constraint failed ({pgEx.ConstraintName})."),

            PostgresErrorCodes.CheckViolation => (
                StatusCodes.Status400BadRequest,
                "Database validation constraint failed.",
                $"Value violates database check constraint ({pgEx.ConstraintName})."),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Database error.",
                "An unexpected database error occurred.")
        };
}
