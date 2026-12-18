
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PayLink.API;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Exceptions;

namespace PayLink.Tests;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public Task InsufficientFunds_ShouldReturnConflict() =>
        AssertProblemAsync(
            new InsufficientFundsException(),
            StatusCodes.Status409Conflict,
            "Conflict",
            "Insufficient available wallet funds.");

    [Fact]
    public Task InvalidPaymentState_ShouldReturnConflict() =>
        AssertProblemAsync(
            new InvalidPaymentStateException("Pending", "Completed"),
            StatusCodes.Status409Conflict,
            "Conflict",
            "Cannot move payment from Pending to Completed.");

    [Fact]
    public Task DomainValidation_ShouldReturnBadRequest() =>
        AssertProblemAsync(
            new DomainValidationException("Invalid amount."),
            StatusCodes.Status400BadRequest,
            "Validation failed",
            "Invalid amount.");

    [Fact]
    public Task ApplicationForbidden_ShouldReturnForbidden() =>
        AssertProblemAsync(
            new ApplicationForbiddenException("Access denied."),
            StatusCodes.Status403Forbidden,
            "Forbidden",
            "Access denied.");

    [Fact]
    public Task ApplicationNotFound_ShouldReturnNotFound() =>
        AssertProblemAsync(
            new ApplicationNotFoundException("Wallet not found."),
            StatusCodes.Status404NotFound,
            "Resource not found",
            "Wallet not found.");

    [Fact]
    public Task ConcurrencyConflict_ShouldReturnSafeConflictDetail() =>
        AssertProblemAsync(
            new DbUpdateConcurrencyException("internal database details"),
            StatusCodes.Status409Conflict,
            "Concurrency conflict",
            "The resource was changed by another operation. Please retry.");

    [Fact]
    public async Task UnexpectedException_ShouldNotExposeInternalMessage()
    {
        var response = await HandleAsync(
            new InvalidOperationException("secret internal detail"));

        Assert.Equal(StatusCodes.Status500InternalServerError, response.StatusCode);

        using var body = JsonDocument.Parse(response.Body);

        Assert.Equal(
            "An unexpected error occurred",
            body.RootElement.GetProperty("title").GetString());

        Assert.DoesNotContain("secret internal detail", response.Body);
    }

    [Theory]
    [InlineData("InsufficientFunds")]
    [InlineData("InvalidPaymentState")]
    public async Task DomainConflictExceptions_ShouldReturn409(string exceptionType)
    {
        DomainException exception = exceptionType switch
        {
            "InsufficientFunds" => new InsufficientFundsException(),
            "InvalidPaymentState" => new InvalidPaymentStateException("Pending", "Completed"),
            _ => throw new ArgumentOutOfRangeException(nameof(exceptionType))
        };

        var response = await HandleAsync(exception);

        Assert.Equal(StatusCodes.Status409Conflict, response.StatusCode);
    }

    private static async Task AssertProblemAsync(
        Exception exception,
        int expectedStatus,
        string expectedTitle,
        string expectedDetail)
    {
        var response = await HandleAsync(exception);

        Assert.Equal(expectedStatus, response.StatusCode);

        using var body = JsonDocument.Parse(response.Body);

        Assert.Equal(
            expectedStatus,
            body.RootElement.GetProperty("status").GetInt32());

        Assert.Equal(
            expectedTitle,
            body.RootElement.GetProperty("title").GetString());

        Assert.Equal(
            expectedDetail,
            body.RootElement.GetProperty("detail").GetString());
    }

    private static async Task<(int StatusCode, string Body)> HandleAsync(
        Exception exception)
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        var context = new DefaultHttpContext
        {
            RequestServices = services
        };

        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/test";

        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        Assert.True(handled);

        responseBody.Position = 0;

        using var reader = new StreamReader(responseBody);
        var body = await reader.ReadToEndAsync();

        return (context.Response.StatusCode, body);
    }
}
