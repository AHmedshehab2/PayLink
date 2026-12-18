using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PayLink.API.Authentication;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Payments;
using PayLink.Application.Refunds;
using PayLink.Domain.Enums;

namespace PayLink.API.Endpoints;

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payments").WithTags("Payments");

        group.MapPost("/", async (
            CreatePaymentRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKeyHeader,
            ClaimsPrincipal user,
            IPaymentExecutionRepository paymentExecutionRepository,
            CreatePaymentHandler handler,
            CancellationToken cancellationToken) =>
        {
            var userId = user.GetRequiredUserId();
            var role = user.GetRequiredRole();

            if (!string.IsNullOrWhiteSpace(idempotencyKeyHeader) &&
                !string.IsNullOrWhiteSpace(request.IdempotencyKey) &&
                !string.Equals(idempotencyKeyHeader.Trim(), request.IdempotencyKey.Trim(), StringComparison.Ordinal))
            {
                throw new ApplicationValidationException("Header Idempotency-Key and body IdempotencyKey do not match.");
            }

            var idempotencyKey = !string.IsNullOrWhiteSpace(idempotencyKeyHeader)
                ? idempotencyKeyHeader.Trim()
                : (request.IdempotencyKey ?? string.Empty).Trim();

            if (role == UserRole.Customer)
            {
                var walletOwnerId = await paymentExecutionRepository.GetCustomerUserIdAsync(
                    request.CustomerWalletId, cancellationToken);
                if (walletOwnerId != userId)
                    throw new ApplicationForbiddenException("Customers can only initiate payments from their own wallet.");
            }

            var command = new CreatePaymentCommand(
                request.CustomerWalletId,
                role == UserRole.Agent ? userId : null,
                request.BillerServiceId,
                request.AccountIdentifier,
                request.BillAmount,
                idempotencyKey);

            var result = await handler.HandleAsync(command, cancellationToken);
            return Results.Ok(result);
        })
        .WithName("CreatePayment")
        .WithSummary("Pay a bill from a customer wallet with idempotency, fraud/limit checks, and fee calculation.")
        .RequireAuthorization("CustomerOrAgent");

        group.MapGet("/", async (
            ClaimsPrincipal user,
            IGetCustomerPaymentsHandler handler,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default) =>
        {
            var payments = await handler.HandleAsync(
                new GetCustomerPaymentsQuery(user.GetRequiredUserId(), page, pageSize),
                cancellationToken);
            return Results.Ok(payments);
        })
        .WithName("GetMyPayments")
        .WithSummary("List paginated payment history for the authenticated customer.")
        .RequireAuthorization("CustomerOnly");

        group.MapGet("/{reference}", async (
            string reference,
            ClaimsPrincipal user,
            IGetPaymentByReferenceHandler handler,
            CancellationToken cancellationToken) =>
        {
            var payment = await handler.HandleAsync(
                new GetPaymentByReferenceQuery(
                    reference,
                    user.GetRequiredUserId(),
                    user.GetRequiredRole()),
                cancellationToken);
            return Results.Ok(payment);
        })
        .WithName("GetPaymentByReference")
        .WithSummary("Search a payment by reference and view its full state transition history.")
        .RequireAuthorization();

        group.MapPost("/{paymentId:guid}/refund-requests", async (
            Guid paymentId,
            RequestRefundRequest request,
            ClaimsPrincipal user,
            IRequestRefundHandler handler,
            CancellationToken cancellationToken) =>
        {
            var refundRequest = await handler.HandleAsync(
                new RequestRefundCommand(user.GetRequiredUserId(), paymentId.ToString(), request.Reason),
                cancellationToken);
            return Results.Created($"/api/refund-requests/{refundRequest.Id}", refundRequest);
        })
        .WithName("RequestPaymentRefund")
        .WithSummary("Request a refund for a completed payment owned by the authenticated customer.")
        .RequireAuthorization("CustomerOnly");

        var refundGroup = app.MapGroup("/api/refund-requests").WithTags("Refunds");

        refundGroup.MapPost("/{refundRequestId:guid}/approve", async (
            Guid refundRequestId,
            ClaimsPrincipal user,
            IDecideRefundHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new DecideRefundCommand(user.GetRequiredUserId(), refundRequestId, true, "Approved after review"),
                cancellationToken);
            return Results.Ok(result);
        })
        .WithName("ApproveRefundRequest")
        .WithSummary("Approve a pending refund request and credit the customer wallet via ledger (Support/Admin).")
        .RequireAuthorization("SupportOrAdmin");

        refundGroup.MapPost("/{refundRequestId:guid}/reject", async (
            Guid refundRequestId,
            ClaimsPrincipal user,
            IDecideRefundHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new DecideRefundCommand(user.GetRequiredUserId(), refundRequestId, false, "Rejected after review"),
                cancellationToken);
            return Results.Ok(result);
        })
        .WithName("RejectRefundRequest")
        .WithSummary("Reject a pending refund request (Support/Admin).")
        .RequireAuthorization("SupportOrAdmin");

        return app;
    }
}
