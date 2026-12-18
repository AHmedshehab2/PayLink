using System.Text.Json;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Exceptions;

namespace PayLink.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message) = exception switch
        {
            ApplicationValidationException or DomainValidationException or ArgumentException =>
                (StatusCodes.Status400BadRequest, exception.Message),
            ApplicationUnauthorizedException =>
                (StatusCodes.Status401Unauthorized, exception.Message),
            ApplicationForbiddenException =>
                (StatusCodes.Status403Forbidden, exception.Message),
            ApplicationNotFoundException =>
                (StatusCodes.Status404NotFound, exception.Message),
            ApplicationConflictException or InsufficientFundsException or InvalidPaymentStateException =>
                (StatusCodes.Status409Conflict, exception.Message),
            DomainException =>
                (StatusCodes.Status422UnprocessableEntity, exception.Message),
            InvalidOperationException =>
                (StatusCodes.Status400BadRequest, exception.Message),
            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected internal error occurred.")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled error processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning("Request {Method} {Path} failed with {StatusCode}: {Message}",
                context.Request.Method, context.Request.Path, statusCode, exception.Message);
        }

        if (context.Response.HasStarted)
            return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var body = JsonSerializer.Serialize(new { error = message });
        await context.Response.WriteAsync(body);
    }
}
