
using PayLink.Infrastructure;
using PayLink.Infrastructure.Data;
using PayLink.API.Payments;
using PayLink.Application.Payments;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Register Infrastructure services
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

app.MapPost("/payments", async (
    [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
    CreatePaymentHttpRequest body,
    PaymentCreationService paymentCreation,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(idempotencyKey))
        return Results.BadRequest(new { error = "The Idempotency-Key header is required." });

    var result = await paymentCreation.CreateOrReplayAsync(
        new CreatePaymentRequest(
            body.CustomerId,
            idempotencyKey,
            body.BillerCode,
            body.BillAmount,
            body.Fee),
        cancellationToken);

    if (result.Outcome == PaymentCreationOutcome.Conflict)
        return Results.Conflict(new { error = "This idempotency key was already used for different payment details." });

    var payment = result.Payment!;
    var response = new
    {
        payment.Id,
        payment.CustomerId,
        payment.BillerCode,
        payment.BillAmount,
        payment.Fee,
        payment.Total,
        Status = payment.Status.ToString(),
        Replayed = result.Outcome == PaymentCreationOutcome.Replayed
    };

    return result.Outcome == PaymentCreationOutcome.Created
        ? Results.Created($"/payments/{payment.Id}", response)
        : Results.Ok(response);
})
.WithName("CreatePayment")
.WithSummary("Create a payment or return the original payment for an idempotent retry.");

app.Run();

public partial class Program
{
}
