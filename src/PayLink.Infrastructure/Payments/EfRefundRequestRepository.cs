using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Application.Refunds;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public sealed class EfRefundRequestRepository : IRefundRequestRepository, IRefundRepository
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

    public async Task<Payment?> GetPaymentForCustomerAsync(
        Guid customerId,
        string paymentReference,
        CancellationToken cancellationToken = default)
    {
        Guid.TryParse(paymentReference, out var paymentId);

        return await _db.Payments
            .Include(payment => payment.CustomerWallet)
            .FirstOrDefaultAsync(payment =>
                payment.CustomerWallet != null &&
                payment.CustomerWallet.UserId == customerId &&
                (payment.Reference == paymentReference ||
                 (paymentId != Guid.Empty && payment.Id == paymentId)),
                cancellationToken);
    }

    public async Task AddRequestAsync(
        RefundRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var exists = await _db.RefundRequests
                .AnyAsync(existing => existing.PaymentId == request.PaymentId, cancellationToken);
            if (exists)
                throw new ApplicationConflictException("A refund request already exists for this payment.");

            _db.RefundRequests.Add(request);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<RefundDecisionContext?> GetDecisionContextAsync(
        Guid refundRequestId,
        Guid approverId,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.RefundRequests
            .FirstOrDefaultAsync(refund => refund.Id == refundRequestId, cancellationToken);
        if (request is null)
            return null;

        var payment = await _db.Payments
            .Include(item => item.CustomerWallet)
            .FirstOrDefaultAsync(item => item.Id == request.PaymentId, cancellationToken);
        var approver = await _db.Users
            .FirstOrDefaultAsync(user => user.Id == approverId, cancellationToken);

        if (payment is null || payment.CustomerWallet is null || approver is null)
            return null;

        return new RefundDecisionContext(
            request,
            payment,
            payment.CustomerWallet,
            approver);
    }

    public async Task SaveDecisionAndEffectsAsync(
        RefundRequest request,
        Wallet customerWallet,
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            _db.AuditLogs.Add(auditLog);
            _db.ChangeTracker.DetectChanges();

            foreach (var entry in _db.ChangeTracker.Entries<LedgerEntry>())
            {
                if (entry.State == EntityState.Modified)
                    entry.State = EntityState.Added;
            }

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
