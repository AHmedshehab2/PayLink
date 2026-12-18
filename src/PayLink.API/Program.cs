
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

var builder = WebApplication.CreateBuilder(args);

// Register Application and Infrastructure services
builder.Services.AddApplication();
builder.Services.AddAccountApplication();
builder.Services.AddWalletApplication();
builder.Services.AddInfrastructure(builder.Configuration);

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

if (app.Environment.IsDevelopment())
{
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
