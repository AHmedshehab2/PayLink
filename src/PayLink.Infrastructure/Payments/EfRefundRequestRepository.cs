using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public sealed class EfRefundRequestRepository : IRefundRequestRepository
{
    private readonly PayLinkDbContext _db;

    public EfRefundRequestRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<RefundRequest?> GetByIdAsync(
        Guid refundRequestId,
        CancellationToken cancellationToken = default)
    {
        return await _db.RefundRequests
            .FirstOrDefaultAsync(r => r.Id == refundRequestId, cancellationToken);
    }

    public async Task<bool> ExistsForPaymentAsync(
        Guid paymentId,
        CancellationToken cancellationToken = default)
    {
        return await _db.RefundRequests
            .AsNoTracking()
            .AnyAsync(r => r.PaymentId == paymentId, cancellationToken);
    }

    public async Task AddAsync(
        RefundRequest refundRequest,
        CancellationToken cancellationToken = default)
    {
        _db.RefundRequests.Add(refundRequest);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveDecisionAsync(
        RefundRequest refundRequest,
        Wallet? walletToCredit,
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        _db.AuditLogs.Add(auditLog);

        if (walletToCredit is not null)
        {
            _db.ChangeTracker.DetectChanges();

            foreach (var entry in _db.ChangeTracker.Entries<LedgerEntry>())
            {
                if (entry.State == EntityState.Modified)
                    entry.State = EntityState.Added;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
