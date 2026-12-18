using Microsoft.EntityFrameworkCore;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Reconciliation;

public sealed class EfReconciliationRepository :
    IReconciliationRepository,
    PayLink.Application.Reconciliation.Services.IReconciliationRepository
{
    private readonly PayLinkDbContext _db;

    public EfReconciliationRepository(PayLinkDbContext db) => _db = db;

    public async Task<IReadOnlyList<Payment>> GetPaymentsForSettlementAsync(
        Guid billerId,
        DateOnly settlementDate,
        CancellationToken cancellationToken = default)
    {
        var (start, end) = UtcDateRange(settlementDate);
        return await _db.Payments
            .Where(payment => payment.BillerService != null &&
                payment.BillerService.BillerId == billerId &&
                payment.CreatedAt >= start && payment.CreatedAt < end)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveReportAsync(
        SettlementFile settlementFile,
        IReadOnlyCollection<ReconciliationDiscrepancy> discrepancies,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settlementFile);
        ArgumentNullException.ThrowIfNull(discrepancies);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        _db.SettlementFiles.Add(settlementFile);
        _db.ReconciliationDiscrepancies.AddRange(discrepancies);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BillerDailyPaymentTotals>> GetDailyTotalsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var (start, end) = UtcDateRange(date);
        var rows = await _db.Payments
            .Where(payment => payment.CreatedAt >= start && payment.CreatedAt < end &&
                payment.BillerService != null && payment.BillerService.Biller != null)
            .GroupBy(payment => new
            {
                payment.BillerService!.BillerId,
                BillerName = payment.BillerService!.Biller!.Name
            })
            .Select(group => new
            {
                group.Key.BillerId,
                group.Key.BillerName,
                PaymentCount = group.Count(),
                Fees = group.Sum(payment => payment.Status == PaymentStatus.Completed
                    ? payment.ServiceFee
                    : 0m),
                Commissions = group.Sum(payment => payment.Status == PaymentStatus.Completed
                    ? payment.AgentCommission
                    : 0m),
                FailureCount = group.Count(payment => payment.Status == PaymentStatus.Failed ||
                    payment.Status == PaymentStatus.Rejected ||
                    payment.Status == PaymentStatus.Refunded)
            })
            .OrderBy(row => row.BillerName)
            .ToListAsync(cancellationToken);

        return rows.Select(row => new BillerDailyPaymentTotals(
            row.BillerId,
            row.BillerName,
            row.PaymentCount,
            row.Fees,
            row.Commissions,
            row.FailureCount)).ToArray();
    }

    private static (DateTimeOffset Start, DateTimeOffset End) UtcDateRange(DateOnly date)
    {
        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        return (start, start.AddDays(1));
    }

    public async Task<IReadOnlyList<ReconciliationDiscrepancy>> GetDiscrepanciesAsync(
        DiscrepancyResolutionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ReconciliationDiscrepancies.AsNoTracking();

        if (status.HasValue)
            query = query.Where(d => d.ResolutionStatus == status.Value);

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .ToListAsync(cancellationToken);
    }
}
