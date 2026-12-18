
using PayLink.Infrastructure;
using PayLink.Infrastructure.Data;
using PayLink.Application.Billers;
using PayLink.Application;
using PayLink.Application.Payments;

var builder = WebApplication.CreateBuilder(args);

// Register Infrastructure services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Register OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// API health check
app.MapGet("/health", () =>
    Results.Ok(new { status = "ok" }));

// Biller catalog API
app.MapGet("/api/billers", async (
    IGetActiveBillersHandler handler,
    CancellationToken cancellationToken) =>
{
    var billers = await handler.HandleAsync(
        new GetActiveBillersQuery(), cancellationToken);

    return Results.Ok(billers);
});

// Database connectivity check
app.MapGet("/health/database", async (PayLinkDbContext dbContext) =>
{
    var canConnect = await dbContext.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new { status = "ok", database = "connected" })
        : Results.Problem(
            title: "Database connection failed",
            statusCode: 503);
});

// Create payment API
app.MapPost("/api/payments", async (
    CreatePaymentCommand command,
    CreatePaymentHandler handler,
    CancellationToken cancellationToken) =>
{
    try
    {
        var result = await handler.HandleAsync(
            command,
            cancellationToken);

        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();

public partial class Program
{
}
