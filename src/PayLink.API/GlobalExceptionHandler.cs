
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Exceptions;

namespace PayLink.API;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
            return false;

        var (statusCode, title, detail) = exception switch
        {
            // Domain conflicts
            InsufficientFundsException =>
                (409, "Conflict", exception.Message),

            InvalidPaymentStateException =>
                (409, "Conflict", exception.Message),

            ApplicationConflictException =>
                (409, "Conflict", exception.Message),

            DbUpdateConcurrencyException =>
                (409, "Concurrency conflict",
                    "The resource was changed by another operation. Please retry."),

            // Application errors
            ApplicationForbiddenException =>
                (403, "Forbidden", exception.Message),

            ApplicationNotFoundException =>
                (404, "Resource not found", exception.Message),

            // Validation errors
            ApplicationValidationException =>
                (400, "Validation failed", exception.Message),

            DomainValidationException =>
                (400, "Validation failed", exception.Message),

            ArgumentException =>
                (400, "Validation failed", exception.Message),

            DomainException =>
                (400, "Validation failed", exception.Message),

            // Unexpected errors
            _ =>
                (500, "An unexpected error occurred",
                    "An unexpected error occurred. Please try again later.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "Unhandled exception processing {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else if (statusCode >= 400)
        {
            _logger.LogWarning(
                "Request rejected with status {StatusCode} for {Method} {Path}: {Message}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path,
                exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: httpContext.Request.Path)
            .ExecuteAsync(httpContext);

        return true;
    }
}
