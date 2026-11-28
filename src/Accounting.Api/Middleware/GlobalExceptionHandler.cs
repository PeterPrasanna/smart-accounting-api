
using Accounting.Application.Exceptions;
using Accounting.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Accounting.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            NotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource not found",
                exception.Message),

            ConflictException => (
                StatusCodes.Status409Conflict,
                "Resource conflict",
                exception.Message),

            DomainException => (
                StatusCodes.Status400BadRequest,
                "Business rule violation",
                exception.Message),

            ArgumentOutOfRangeException => (
                StatusCodes.Status400BadRequest,
                "Invalid parameter",
                "A request parameter is outside the allowed range."),

            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency conflict",
                "The resource was modified by another operation."),

            DbUpdateException
                {
                    InnerException: SqlException
                    {
                        Number: 547 or 2601 or 2627
                    }
                } => (
                    StatusCodes.Status409Conflict,
                    "Database constraint violation",
                    "The operation conflicts with existing data."),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal server error",
                "An unexpected error occurred.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "Unexpected error while processing {Path}",
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Request failed with status {StatusCode} at {Path}",
                statusCode,
                httpContext.Request.Path);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path.Value
        };

        problemDetails.Extensions["traceId"] =
            httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }
}
