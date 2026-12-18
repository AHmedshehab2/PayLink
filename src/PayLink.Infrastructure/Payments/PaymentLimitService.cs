
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public sealed class PaymentLimitService : IPaymentLimitService
{
    private readonly PayLinkDbContext _context;

    public PaymentLimitService(PayLinkDbContext context)
    {
        _context = context;
    }

    public async Task EnsureDailyLimitAsync(
        Guid userId,
        decimal paymentAmount,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new DomainValidationException("User ID is required.");

        if (paymentAmount <= 0)
            throw new DomainValidationException("Payment amount must be greater than zero.");

        var user = await _context.Users
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new DomainValidationException("User was not found.");

        var now = DateTimeOffset.UtcNow;

        if (user.IsBlockedAt(now))
            throw new DomainException("User is blocked.");

        // Velocity Check: More than 5 payments within 60 seconds.
        var oneMinuteAgo = now.AddSeconds(-60);

        var recentPayments = await _context.Payments
            .CountAsync(x =>
                x.CustomerWallet != null &&
                x.CustomerWallet.UserId == userId &&
                x.CreatedAt >= oneMinuteAgo &&
                x.CreatedAt <= now,
                cancellationToken);

        if (recentPayments >= 5)
        {
            user.Block(now.AddMinutes(10), "Exceeded payment velocity limit.");
            await _context.SaveChangesAsync(cancellationToken);

            throw new DomainException(
                "Payment limit exceeded. User blocked for 10 minutes.");
        }

        // Daily Payment Limit Check.
        var startOfDay = new DateTimeOffset(
            now.Year, now.Month, now.Day, 0, 0, 0, now.Offset);

        var dailyTotal = await _context.Payments
            .Where(x =>
                x.CustomerWallet != null &&
                x.CustomerWallet.UserId == userId &&
                x.Status == PaymentStatus.Completed &&
                x.CreatedAt >= startOfDay &&
                x.CreatedAt <= now)
            .SumAsync(x => (decimal?)x.TotalAmount, cancellationToken) ?? 0m;

        if (dailyTotal + paymentAmount > user.GetDailyPaymentLimit())
        {
            throw new DomainValidationException(
                $"Daily payment limit exceeded. Your limit is {user.GetDailyPaymentLimit():N2} EGP.");
        }
    }
}
