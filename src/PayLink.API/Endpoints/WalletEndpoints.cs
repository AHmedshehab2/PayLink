using System.Security.Claims;
using PayLink.API.Authentication;
using PayLink.Application.Wallets;
using PayLink.Domain.Enums;

namespace PayLink.API.Endpoints;

public static class WalletEndpoints
{
    public static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/wallet").WithTags("Wallet");

        group.MapGet("/", async (
            ClaimsPrincipal user,
            IGetWalletSummaryHandler handler,
            CancellationToken cancellationToken) =>
        {
            var summary = await handler.HandleAsync(
                new GetWalletSummaryQuery(user.GetRequiredUserId()),
                cancellationToken);
            return Results.Ok(summary);
        })
        .WithName("GetWalletSummary")
        .WithSummary("View the authenticated customer's available and held wallet balances.")
        .RequireAuthorization("CustomerOnly");

        group.MapGet("/history", async (
            ClaimsPrincipal user,
            IGetWalletHistoryHandler handler,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var entries = await handler.HandleAsync(
                new GetWalletHistoryQuery(user.GetRequiredUserId(), page, pageSize),
                cancellationToken);
            return Results.Ok(entries);
        })
        .WithName("GetWalletHistory")
        .WithSummary("View paginated ledger history for the authenticated customer's wallet.")
        .RequireAuthorization("CustomerOnly");

        group.MapPost("/topups/card", async (
            TopUpCardRequest request,
            ClaimsPrincipal user,
            ITopUpWalletHandler handler,
            CancellationToken cancellationToken) =>
        {
            var customerId = user.GetRequiredUserId();
            var result = await handler.HandleAsync(
                new TopUpWalletCommand(customerId, customerId, request.Amount, TopUpMethod.Card),
                cancellationToken);
            return Results.Created($"/api/wallet/history", result);
        })
        .WithName("TopUpWalletByCard")
        .WithSummary("Top up the authenticated customer's wallet using simulated card payment.")
        .RequireAuthorization("CustomerOnly");

        group.MapPost("/topups/agent-cash", async (
            AgentCashTopUpRequest request,
            ClaimsPrincipal user,
            ITopUpWalletHandler handler,
            CancellationToken cancellationToken) =>
        {
            var agentId = user.GetRequiredUserId();
            var result = await handler.HandleAsync(
                new TopUpWalletCommand(
                    request.CustomerId,
                    agentId,
                    request.Amount,
                    TopUpMethod.AgentCash,
                    request.ExternalReference),
                cancellationToken);
            return Results.Created($"/api/wallet/history", result);
        })
        .WithName("TopUpWalletByAgentCash")
        .WithSummary("Allow an active agent to credit a customer's wallet via cash receipt.")
        .RequireAuthorization("AgentOnly");

        return app;
    }
}
