using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PayLink.API.Middleware;
using PayLink.Domain.Exceptions;

namespace PayLink.Tests;

public sealed class ExceptionMiddlewareTests
{
    [Fact]
    public async Task DomainValidationException_BecomesBadRequestProblemDetails()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var builder = new ApplicationBuilder(services);
        builder.UsePayLinkExceptionHandling();
        builder.Run(_ => throw new DomainValidationException("A payment amount is invalid."));
        var app = builder.Build();
        var context = new DefaultHttpContext { RequestServices = services };
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        await app(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        responseBody.Position = 0;
        using var document = await System.Text.Json.JsonDocument.ParseAsync(responseBody);
        Assert.Equal("Invalid request", document.RootElement.GetProperty("title").GetString());
    }
}
