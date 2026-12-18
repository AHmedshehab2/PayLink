using Microsoft.AspNetCore.Mvc;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Exceptions;

namespace PayLink.API.Middleware;

public static class PayLinkExceptionHandlingMiddleware
{
    public static IApplicationBuilder UsePayLinkExceptionHandling(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                var (statusCode, title, detail) = Map(exception);
                context.Response.Clear();
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/problem+json";
                var problem = new ProblemDetails
                {
                    Status = statusCode,
                    Title = title,
                    Detail = detail,
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(
                    System.Text.Json.JsonSerializer.Serialize(problem),
                    context.RequestAborted);
            }
        });
    }

    private static (int StatusCode, string Title, string Detail) Map(Exception exception) => exception switch
    {
        ApplicationValidationException or DomainValidationException or ArgumentException =>
            (StatusCodes.Status400BadRequest, "Invalid request", exception.Message),
        ApplicationNotFoundException =>
            (StatusCodes.Status404NotFound, "Resource not found", exception.Message),
        ApplicationConflictException or InvalidPaymentStateException =>
            (StatusCodes.Status409Conflict, "Request conflicts with current state", exception.Message),
        InsufficientFundsException =>
            (StatusCodes.Status422UnprocessableEntity, "Insufficient funds", exception.Message),
        DomainException =>
            (StatusCodes.Status409Conflict, "Request conflicts with business rules", exception.Message),
        ApplicationForbiddenException =>
            (StatusCodes.Status403Forbidden, "Forbidden", exception.Message),
        BillerInquiryFailedException =>
            (StatusCodes.Status502BadGateway, "Biller inquiry failed", exception.Message),
        InvalidOperationException =>
            (StatusCodes.Status400BadRequest, "Request could not be completed", exception.Message),
        _ =>
            (StatusCodes.Status500InternalServerError, "Unexpected server error", "The request could not be completed.")
    };
}
