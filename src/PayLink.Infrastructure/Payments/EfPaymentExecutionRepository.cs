
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public sealed class EfPaymentExecutionRepository : IPaymentExecutionRepository
{
    private const int MaximumAuditReasonLength = 500;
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
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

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
            .Include(x => x.User)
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
                .Include(x => x.LedgerEntries)
                .Include(x => x.Holds)
                .FirstOrDefaultAsync(
                    x => x.UserId == command.AgentId.Value,
                    cancellationToken);

            if (agentWallet is null)
                throw new InvalidOperationException("Agent wallet not found.");
        }

        var paymentId = Guid.NewGuid();
        var reference = $"PAY-{Guid.NewGuid():N}";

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

        var actorId = command.AgentId ?? customerWallet.UserId;
        var actorType = command.AgentId.HasValue
            ? AuditActorType.Agent
            : AuditActorType.Customer;
        var paymentDetails = JsonSerializer.Serialize(new
        {
            paymentReference = reference,
            billAmount = payment.BillAmount,
            serviceFee,
            totalAmount = payment.TotalAmount,
            idempotencyKey = command.IdempotencyKey
        });

        _db.AuditLogs.Add(new AuditLog(
            Guid.NewGuid(), actorId, actorType,
            "PaymentInitiated", nameof(Payment), payment.Id.ToString(),
            "Customer initiated a bill payment.", paymentDetails));
        _db.AuditLogs.Add(new AuditLog(
            Guid.NewGuid(), actorId, actorType,
            "WalletHoldPlaced", nameof(Wallet), customerWallet.Id.ToString(),
            "Funds were held before submitting the payment to the biller.", paymentDetails));

        _db.Payments.Add(payment);

        _db.ChangeTracker.DetectChanges();

        // Explicitly mark the new hold and ledger entries as Added.
        foreach (var entry in _db.ChangeTracker.Entries<WalletHold>())
        {
            if (entry.Entity.PaymentId == paymentId)
                entry.State = EntityState.Added;
        }

        foreach (var entry in _db.ChangeTracker.Entries<LedgerEntry>())
        {
            if (entry.Entity.PaymentId == paymentId)
                entry.State = EntityState.Added;
        }

        // Remember existing tracked IDs before the first save.
        var existingLedgerIds = _db.ChangeTracker
            .Entries<LedgerEntry>()
            .Select(x => x.Entity.Id)
            .ToHashSet();

        var existingHistoryIds = _db.ChangeTracker
            .Entries<PaymentStateHistory>()
            .Select(x => x.Entity.Id)
            .ToHashSet();

        await _db.SaveChangesAsync(cancellationToken);

        // Execute the biller request.
        var billerResult = await _gateway.PayAsync(
            command.AccountIdentifier,
            command.BillAmount,
            cancellationToken);

        if (billerResult.IsSuccess)
        {
            customerWallet.CaptureHold(paymentId, reference);

            payment.MarkCompleted(
                billerResult.TransactionReference!,
                command.AgentId.HasValue,
                agentWallet);
        }
        else
        {
            var failureReason =
                billerResult.FailureReason ?? "Biller payment failed.";

            customerWallet.ReleaseHold(paymentId, failureReason);

            payment.MarkFailed(failureReason);
            payment.MarkRefunded();
        }

        var finalAction = payment.Status == PaymentStatus.Completed
            ? "PaymentCompleted"
            : "PaymentFailedAndRefunded";
        var resultDetails = JsonSerializer.Serialize(new
        {
            paymentReference = reference,
            payment.Status,
            payment.BillerTxRef,
            payment.FailureReason,
            payment.AgentCommission
        });
        _db.AuditLogs.Add(new AuditLog(
            Guid.NewGuid(), actorId, actorType,
            finalAction, nameof(Payment), payment.Id.ToString(),
            TruncateAuditReason(payment.FailureReason ?? "Biller payment result was recorded."), resultDetails));
        _db.AuditLogs.Add(new AuditLog(
            Guid.NewGuid(), actorId, actorType,
            payment.Status == PaymentStatus.Completed ? "WalletHoldCaptured" : "WalletHoldReleased",
            nameof(Wallet), customerWallet.Id.ToString(),
            payment.Status == PaymentStatus.Completed
                ? "The payment was confirmed and held funds were captured."
                : "The biller refused the payment and held funds were returned.",
            resultDetails));

        if (payment.AgentId.HasValue && payment.AgentCommission > 0m && agentWallet is not null)
        {
            _db.AuditLogs.Add(new AuditLog(
                Guid.NewGuid(), null, AuditActorType.System,
                "AgentCommissionCredited", nameof(Wallet), agentWallet.Id.ToString(),
                "Commission was credited after successful payment completion.", resultDetails));
        }

        AddCustomerPaymentNotifications(customerWallet.User, payment);

        // Detect entities added to aggregate collections after the first save.
        _db.ChangeTracker.DetectChanges();

        // New ledger entries must be INSERTs, not UPDATEs.
        foreach (var entry in _db.ChangeTracker.Entries<LedgerEntry>())
        {
            if (entry.Entity.PaymentId == paymentId &&
                !existingLedgerIds.Contains(entry.Entity.Id))
            {
                entry.State = EntityState.Added;
            }
        }

        // New payment history records must also be INSERTs.
        foreach (var entry in _db.ChangeTracker.Entries<PaymentStateHistory>())
        {
            if (entry.Entity.PaymentId == paymentId &&
                !existingHistoryIds.Contains(entry.Entity.Id))
            {
                entry.State = EntityState.Added;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(payment, promotionApplied);
    }

    private void AddCustomerPaymentNotifications(User? customer, Payment payment)
    {
        if (customer is null || payment.Status is not (PaymentStatus.Completed or PaymentStatus.Refunded))
            return;

        var completed = payment.Status == PaymentStatus.Completed;
        var template = completed ? "PAYMENT_COMPLETED" : "PAYMENT_FAILED";
        var body = completed
            ? $"Payment {payment.Reference} completed. Total: {payment.TotalAmount:0.00} EGP."
            : $"Payment {payment.Reference} failed and the held funds were returned. {payment.FailureReason}";

        _db.Notifications.Add(new Notification(
            Guid.NewGuid(), payment.Id, customer.Id,
            NotificationChannel.Sms, template, customer.Phone, body));
        _db.Notifications.Add(new Notification(
            Guid.NewGuid(), payment.Id, customer.Id,
            NotificationChannel.Push, template, customer.Id.ToString(), body));
    }

    private static string TruncateAuditReason(string reason) =>
        reason.Length <= MaximumAuditReasonLength
            ? reason
            : reason[..MaximumAuditReasonLength];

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
