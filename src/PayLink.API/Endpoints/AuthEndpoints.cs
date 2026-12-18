using System.Security.Claims;
using PayLink.API.Authentication;
using PayLink.Application.Accounts;

namespace PayLink.API.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/register", async (
            RegisterCustomerCommand command,
            IRegisterCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var account = await handler.HandleAsync(command, cancellationToken);
            return Results.Created($"/api/accounts/{account.UserId}", account);
        })
        .WithName("RegisterCustomer")
        .WithSummary("Register a new customer account with Basic verification and an EGP wallet.")
        .AllowAnonymous();

        group.MapPost("/login", async (
            LoginCommand command,
            ILoginHandler handler,
            CancellationToken cancellationToken) =>
        {
            var auth = await handler.HandleAsync(command, cancellationToken);
            return Results.Ok(auth);
        })
        .WithName("Login")
        .WithSummary("Authenticate with email and password to receive a JWT access token.")
        .AllowAnonymous();

        group.MapGet("/me", async (
            ClaimsPrincipal user,
            IGetMyProfileHandler handler,
            CancellationToken cancellationToken) =>
        {
            var profile = await handler.HandleAsync(
                new GetMyProfileQuery(user.GetRequiredUserId()),
                cancellationToken);
            return Results.Ok(profile);
        })
        .WithName("GetMyProfile")
        .WithSummary("Get the currently authenticated user's profile and daily limit.")
        .RequireAuthorization();

        return app;
    }
}
