using System.Security.Claims;
using PayLink.API.Authentication;
using PayLink.Application.Accounts;

namespace PayLink.API.Endpoints;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/accounts").WithTags("Accounts");

        group.MapPost("/{customerId:guid}/verify", async (
            Guid customerId,
            ClaimsPrincipal user,
            IVerifyCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new VerifyCustomerCommand(customerId, user.GetRequiredUserId()),
                cancellationToken);
            return Results.Ok(result);
        })
        .WithName("VerifyCustomer")
        .WithSummary("Upgrade an active Basic customer to Verified (30,000 EGP daily limit).")
        .RequireAuthorization("SupportOrAdmin");

        group.MapPost("/{userId:guid}/block", async (
            Guid userId,
            BlockUserRequest request,
            ClaimsPrincipal user,
            IBlockUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new BlockUserCommand(userId, user.GetRequiredUserId(), request.Reason, request.BlockedUntil),
                cancellationToken);
            return Results.Ok(result);
        })
        .WithName("BlockAccount")
        .WithSummary("Block a user account with an audit reason and optional expiry.")
        .RequireAuthorization("SupportOrAdmin");

        group.MapPost("/{userId:guid}/unblock", async (
            Guid userId,
            UnblockUserRequest request,
            ClaimsPrincipal user,
            IUnblockUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new UnblockUserCommand(userId, user.GetRequiredUserId(), request.Reason),
                cancellationToken);
            return Results.Ok(result);
        })
        .WithName("UnblockAccount")
        .WithSummary("Unblock a user account and record an audit log entry.")
        .RequireAuthorization("SupportOrAdmin");

        return app;
    }
}
