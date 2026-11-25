
using PayLink.Infrastructure;
using PayLink.Infrastructure.Data;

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

app.Run();

public partial class Program
{
}
