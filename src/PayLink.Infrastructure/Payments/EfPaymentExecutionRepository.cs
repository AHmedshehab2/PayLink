
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public sealed class EfPaymentExecutionRepository : IPaymentExecutionRepository
{
    private readonly PayLinkDbContext _db;
    private readonly IBillerPaymentGateway _gateway;

    public EfPaymentExecutionRepository(
        PayLinkDbContext db,
        IBillerPaymentGateway gateway)
    {
        _db = db;
        _gateway = gateway;
    }

    public async Task<CreatePaymentResult?> FindByIdempotencyKeyAsync(
        string key,
        CancellationToken cancellationToken)
    {
        var payment = await _db.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.IdempotencyKey == key,
                cancellationToken);

        return payment is null ? null : Map(payment, false);
    }

    public async Task<Guid> GetCustomerUserIdAsync(
        Guid walletId,
        CancellationToken cancellationToken)
    {
        var userId = await _db.Wallets
            .Where(x => x.Id == walletId)
            .Select(x => (Guid?)x.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        return userId ?? throw new InvalidOperationException(
            "Customer wallet was not found.");
    }

    public async Task<CreatePaymentResult> ExecuteAsync(
        CreatePaymentCommand command,
        decimal serviceFee,
        bool promotionApplied,
        CancellationToken cancellationToken)
    {
        Guid paymentId;
        string reference;

        // Phase 1: Create payment and reserve customer funds.
        await using (var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken))
        {
            var existing = await _db.Payments
                .FirstOrDefaultAsync(
                    x => x.IdempotencyKey == command.IdempotencyKey,
                    cancellationToken);

            if (existing is not null)
            {
                await transaction.CommitAsync(cancellationToken);
                return Map(existing, promotionApplied);
            }

            var customerWallet = await _db.Wallets
                .Include(x => x.LedgerEntries)
                .Include(x => x.Holds)
                .FirstOrDefaultAsync(
                    x => x.Id == command.CustomerWalletId,
                    cancellationToken);

            if (customerWallet is null)
                throw new InvalidOperationException("Customer wallet not found.");

            Wallet? agentWallet = null;

            if (command.AgentId.HasValue)
            {
                var agent = await _db.Users
                    .FirstOrDefaultAsync(
                        x => x.Id == command.AgentId.Value,
                        cancellationToken);

                if (agent is null || agent.Role != UserRole.Agent)
                    throw new InvalidOperationException("Invalid agent.");

                agentWallet = await _db.Wallets
                    .FirstOrDefaultAsync(
                        x => x.UserId == command.AgentId.Value,
                        cancellationToken);

                if (agentWallet is null)
                    throw new InvalidOperationException("Agent wallet not found.");
            }

            paymentId = Guid.NewGuid();
            reference = $"PAY-{Guid.NewGuid():N}";

            var payment = new Payment(
                paymentId,
                reference,
                command.IdempotencyKey,
                command.CustomerWalletId,
                command.AgentId,
                command.BillerServiceId,
                command.AccountIdentifier,
                command.BillAmount,
                serviceFee);

            customerWallet.PlaceHold(
                paymentId,
                command.BillAmount + serviceFee,
                reference);

            payment.MarkFundsHeld();
            payment.MarkSentToBiller();

            _db.Payments.Add(payment);

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // Phase 2: Call the external gateway without holding database locks.
        _db.ChangeTracker.Clear();

        BillerPaymentResult billerResult;

        try
        {
            billerResult = await _gateway.PayAsync(
                command.BillerServiceId,
                command.AccountIdentifier,
                command.BillAmount,
                cancellationToken);
        }
        catch (Exception)
        {
            billerResult = new BillerPaymentResult(
                BillerPaymentOutcome.Unknown,
                null,
                "No definite response received from biller.");
        }

        // Phase 3: Load fresh entities and persist the gateway outcome.
        await using var resultTransaction =
            await _db.Database.BeginTransactionAsync(CancellationToken.None);

        var savedPayment = await _db.Payments
            .Include(x => x.StateHistory)
            .FirstOrDefaultAsync(
                x => x.Id == paymentId,
                CancellationToken.None);

        if (savedPayment is null)
            throw new InvalidOperationException("Payment record was not found.");

        var savedCustomerWallet = await _db.Wallets
            .Include(x => x.LedgerEntries)
            .Include(x => x.Holds)
            .FirstOrDefaultAsync(
                x => x.Id == command.CustomerWalletId,
                CancellationToken.None);

        if (savedCustomerWallet is null)
            throw new InvalidOperationException("Customer wallet not found.");

        Wallet? savedAgentWallet = null;

        if (command.AgentId.HasValue)
        {
            savedAgentWallet = await _db.Wallets
                .Include(x => x.LedgerEntries)
                .Include(x => x.Holds)
                .FirstOrDefaultAsync(
                    x => x.UserId == command.AgentId.Value,
                    CancellationToken.None);

            if (savedAgentWallet is null)
                throw new InvalidOperationException("Agent wallet not found.");
        }

        switch (billerResult.Outcome)
        {
            case BillerPaymentOutcome.Succeeded:
                savedCustomerWallet.CaptureHold(paymentId, reference);

                savedPayment.MarkCompleted(
                    billerResult.TransactionReference,
                    command.AgentId.HasValue,
                    savedAgentWallet);

                AddPaymentNotification(
                    savedPayment.Id,
                    savedCustomerWallet.UserId,
                    "PAYMENT_COMPLETED",
                    $"Payment {savedPayment.Reference} completed. Amount {savedPayment.TotalAmount:N2} EGP.");
                break;

            case BillerPaymentOutcome.Failed:
                var failureReason =
                    billerResult.FailureReason ?? "Biller payment failed.";

                savedCustomerWallet.ReleaseHold(paymentId, failureReason);
                savedPayment.MarkFailed(failureReason);
                savedPayment.MarkRefunded();

                AddPaymentNotification(
                    savedPayment.Id,
                    savedCustomerWallet.UserId,
                    "PAYMENT_FAILED",
                    $"Payment {savedPayment.Reference} failed: {failureReason}");
                break;

            case BillerPaymentOutcome.Unknown:
                var unknownReason = billerResult.FailureReason ??
                    "Biller payment result is unknown. Funds remain on hold.";
                savedPayment.MarkUnknown(unknownReason);

                AddPaymentNotification(
                    savedPayment.Id,
                    savedCustomerWallet.UserId,
                    "PAYMENT_UNKNOWN",
                    $"Payment {savedPayment.Reference} is being processed. {unknownReason}");
                break;

            default:
                throw new InvalidOperationException(
                    "Unsupported biller payment outcome.");
        }

        await _db.SaveChangesAsync(CancellationToken.None);
        await resultTransaction.CommitAsync(CancellationToken.None);

        return Map(savedPayment, promotionApplied);
    }

    private void AddPaymentNotification(Guid paymentId, Guid userId, string templateCode, string body)
    {
        var notification = new Notification(
            Guid.NewGuid(),
            paymentId,
            userId,
            NotificationChannel.Push,
            templateCode,
            userId.ToString(),
            body);
        notification.MarkSent();
        _db.Notifications.Add(notification);
    }

    private static CreatePaymentResult Map(
        Payment payment,
        bool promotionApplied)
    {
        return new CreatePaymentResult(
            payment.Id,
            payment.Reference,
            payment.Status.ToString(),
            payment.BillAmount,
            payment.ServiceFee,
            payment.TotalAmount,
            payment.AgentCommission,
            promotionApplied,
            payment.BillerTxRef,
            payment.FailureReason);
    }
}
