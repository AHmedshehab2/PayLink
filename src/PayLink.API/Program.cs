
using PayLink.Infrastructure;
using PayLink.Infrastructure.Data;
using PayLink.Application.Billers;
using PayLink.Application;
using PayLink.Application.Payments;
using PayLink.API.Middleware;
using PayLink.Application.Reconciliation;
using PayLink.Infrastructure.Reconciliation;
using PayLink.API.BackgroundServices;

var builder = WebApplication.CreateBuilder(args);

// Register Infrastructure services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<NotificationDispatchWorker>();

// Register OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UsePayLinkExceptionHandling();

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
    var result = await handler.HandleAsync(command, cancellationToken);
    return Results.Ok(result);
});

// These administrative operations stay local until the Phase 4 authentication policies are wired.
if (app.Environment.IsDevelopment())
{
    // Upload settlement CSV as a raw text/csv request body.
    app.MapPost("/api/operations/billers/{billerId:guid}/settlement", async (
        Guid billerId,
        DateOnly settlementDate,
        HttpRequest request,
        SettlementCsvParser parser,
        IReconcileSettlementHandler handler,
        CancellationToken cancellationToken) =>
    {
        if (request.ContentLength is > 10_000_000)
            return Results.Problem("Settlement CSV cannot exceed 10 MB.", statusCode: StatusCodes.Status413PayloadTooLarge);

        if (request.ContentType is null ||
            !(request.ContentType.StartsWith("text/csv", StringComparison.OrdinalIgnoreCase) ||
              request.ContentType.StartsWith("application/csv", StringComparison.OrdinalIgnoreCase)))
            return Results.BadRequest(new { error = "Content-Type must be text/csv or application/csv." });

        var fileName = request.Headers["X-File-Name"].ToString();
        if (string.IsNullOrWhiteSpace(fileName))
            return Results.BadRequest(new { error = "X-File-Name header is required." });

        var entries = await parser.ParseAsync(request.Body, cancellationToken);
        var report = await handler.HandleAsync(
            new ReconcileSettlementCommand(billerId, settlementDate, Path.GetFileName(fileName), entries),
            cancellationToken);
        return Results.Ok(report);
    });

    app.MapGet("/api/operations/payment-totals", async (
        DateOnly date,
        IGetDailyPaymentTotalsHandler handler,
        CancellationToken cancellationToken) =>
    {
        var report = await handler.HandleAsync(new GetDailyPaymentTotalsQuery(date), cancellationToken);
        return Results.Ok(report);
    });
}

app.Run();

public partial class Program
{
}
