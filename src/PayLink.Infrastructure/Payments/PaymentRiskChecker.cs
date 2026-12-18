using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

/// <summary>Applies the payment velocity rule and persists a ten minute customer block.</summary>
public sealed class PaymentRiskChecker : IPaymentRiskChecker
{
    private const int MaximumRecentAttempts = 5;
    private static readonly TimeSpan VelocityWindow = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(10);

    private readonly PayLinkDbContext _db;
    private readonly TimeProvider _timeProvider;

    public PaymentRiskChecker(PayLinkDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<string?> GetRejectionReasonAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer id is required.", nameof(customerId));

        var customer = await _db.Users.FirstOrDefaultAsync(
            user => user.Id == customerId, cancellationToken)
            ?? throw new InvalidOperationException("Customer was not found.");

        var now = _timeProvider.GetUtcNow();
        if (customer.IsBlockedAt(now))
            return "This customer account is blocked from making payments.";

        var windowStart = now - VelocityWindow;
        var recentAttempts = await _db.Payments.CountAsync(
            payment => _db.Wallets.Any(wallet =>
                wallet.Id == payment.CustomerWalletId && wallet.UserId == customerId)
                && payment.CreatedAt >= windowStart
                && payment.CreatedAt <= now,
            cancellationToken);

        if (recentAttempts < MaximumRecentAttempts)
            return null;

        const string reason = "Payment velocity limit exceeded; the customer is blocked for 10 minutes.";
        customer.Block(now.Add(BlockDuration), reason);
        await _db.SaveChangesAsync(cancellationToken);
        return reason;
    }
}
