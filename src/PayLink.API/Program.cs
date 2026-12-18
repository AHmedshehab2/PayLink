
using Microsoft.AspNetCore.Authentication;
using PayLink.API;
using PayLink.API.Authentication;
using PayLink.API.Endpoints;
using PayLink.Application;
using PayLink.Application.Billers;
using PayLink.Application.Payments;
using PayLink.Domain.Enums;
using PayLink.Infrastructure;
using PayLink.Infrastructure.Data;
using PayLink.API.Middleware;
using PayLink.Application.Reconciliation;
using PayLink.Infrastructure.Reconciliation;
using PayLink.API.BackgroundServices;

var builder = WebApplication.CreateBuilder(args);

// Register Application and Infrastructure services
builder.Services.AddApplication();
builder.Services.AddAccountApplication();
builder.Services.AddWalletApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<NotificationDispatchWorker>();

// Register JWT Bearer Authentication and Role Authorization
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, JwtBearerAuthenticationHandler>("Bearer", _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CustomerOnly", policy => policy.RequireRole(nameof(UserRole.Customer)));
    options.AddPolicy("AgentOnly", policy => policy.RequireRole(nameof(UserRole.Agent)));
    options.AddPolicy("CustomerOrAgent", policy =>
        policy.RequireRole(nameof(UserRole.Customer), nameof(UserRole.Agent)));
    options.AddPolicy("SupportOrAdmin", policy =>
        policy.RequireRole(nameof(UserRole.Support), nameof(UserRole.Admin)));
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(nameof(UserRole.Admin)));
});

// Register OpenAPI and centralized exception handling
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UsePayLinkExceptionHandling();
app.UseAuthentication();
app.UseAuthorization();

// Health checks
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithTags("Health")
    .WithName("HealthCheck")
    .WithSummary("Basic API liveness check.")
    .AllowAnonymous();

app.MapGet("/health/database", async (PayLinkDbContext dbContext) =>
{
    var canConnect = await dbContext.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new { status = "ok", database = "connected" })
        : Results.Problem(
            title: "Database connection failed",
            statusCode: 503);
})
.WithTags("Health")
.WithName("DatabaseHealthCheck")
.WithSummary("PostgreSQL database connectivity check.")
.AllowAnonymous();

// Application and API endpoints
app.MapAuthEndpoints();
app.MapAccountEndpoints();
app.MapWalletEndpoints();
app.MapBillerEndpoints();
app.MapPaymentEndpoints();
app.MapAdminAndSupportEndpoints();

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

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
    try
    {
        if (db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true)
        {
            await PayLinkDbSeeder.SeedAsync(db);
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Database migration/seed skipped or failed at startup.");
    }
}

app.Run();

public partial class Program
{
}
