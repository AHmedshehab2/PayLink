using Microsoft.AspNetCore.Authentication;
using PayLink.API.Authentication;
using PayLink.API.Endpoints;
using PayLink.API.Middleware;
using PayLink.Application;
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

// Register OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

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

// Application & API endpoints
app.MapAuthEndpoints();
app.MapAccountEndpoints();
app.MapWalletEndpoints();
app.MapBillerEndpoints();
app.MapPaymentEndpoints();
app.MapAdminAndSupportEndpoints();

app.Run();

public partial class Program
{
}
