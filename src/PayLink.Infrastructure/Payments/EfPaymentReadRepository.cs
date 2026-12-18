using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public sealed class EfPaymentReadRepository : IPaymentReadRepository
{
    private readonly PayLinkDbContext _db;

    public EfPaymentReadRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Payment>> GetForCustomerAsync(
        Guid customerId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _db.Payments
            .AsNoTracking()
            .Include(payment => payment.BillerService)
            .Include(payment => payment.StateHistory)
            .Where(payment => payment.CustomerWallet != null &&
                payment.CustomerWallet.UserId == customerId)
            .OrderByDescending(payment => payment.CreatedAt)
            .ThenByDescending(payment => payment.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<Payment?> GetByReferenceForCustomerAsync(
        Guid customerId,
        string reference,
        CancellationToken cancellationToken = default)
    {
        return await _db.Payments
            .AsNoTracking()
            .Include(payment => payment.BillerService)
            .Include(payment => payment.StateHistory)
            .FirstOrDefaultAsync(payment =>
                payment.CustomerWallet != null &&
                payment.CustomerWallet.UserId == customerId &&
                payment.Reference == reference,
                cancellationToken);
    }

    public async Task<IReadOnlyList<LedgerEntry>> GetLedgerActionsForPaymentAsync(
        Guid customerId,
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        return await _db.LedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.PaymentId == paymentId &&
                entry.Wallet != null &&
                entry.Wallet.UserId == customerId)
            .OrderBy(entry => entry.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Payment?> GetByReferenceWithHistoryAsync(
        string reference,
        CancellationToken cancellationToken = default)
    {
        return await _db.Payments
            .AsNoTracking()
            .Include(p => p.CustomerWallet)
            .Include(p => p.StateHistory)
            .FirstOrDefaultAsync(p => p.Reference == reference, cancellationToken);
    }

    public async Task<Payment?> GetByIdWithWalletAsync(
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Payments
            .Include(p => p.CustomerWallet)
                .ThenInclude(w => w!.LedgerEntries)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
    }

    public async Task<IReadOnlyList<Payment>> GetByCustomerUserIdAsync(
        Guid customerUserId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _db.Payments
            .AsNoTracking()
            .Where(p => p.CustomerWallet != null && p.CustomerWallet.UserId == customerUserId)
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<DailyTotalsReportDto> GetDailyTotalsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var end = start.AddDays(1);

        var payments = await _db.Payments
            .AsNoTracking()
            .Include(p => p.BillerService)
                .ThenInclude(s => s!.Biller)
            .Where(p => p.CreatedAt >= start && p.CreatedAt < end)
            .ToListAsync(cancellationToken);

        var byBiller = payments
            .GroupBy(p => new
            {
                Code = p.BillerService?.Biller?.Code ?? "UNKNOWN",
                Name = p.BillerService?.Biller?.Name ?? "Unknown Biller"
            })
            .OrderBy(g => g.Key.Name)
            .Select(g => new BillerDailyTotalDto(
                g.Key.Code,
                g.Key.Name,
                g.Count(),
                g.Count(p => p.Status == PaymentStatus.Completed),
                g.Count(p => p.Status is PaymentStatus.Failed or PaymentStatus.Rejected or PaymentStatus.Refunded),
                g.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.BillAmount),
                g.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.ServiceFee),
                g.Where(p => p.Status == PaymentStatus.Completed).Sum(p => p.AgentCommission)))
            .ToArray();

        return new DailyTotalsReportDto(
            date,
            payments.Count,
            byBiller.Sum(b => b.FeesEarned),
            byBiller.Sum(b => b.CommissionsPaid),
            byBiller);
    }
}
