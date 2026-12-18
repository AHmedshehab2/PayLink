using Microsoft.EntityFrameworkCore;
using PayLink.Application.Wallets;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Wallets;

public sealed class EfWalletRepository : IWalletReadRepository, IWalletTopUpRepository
{
    private readonly PayLinkDbContext _db;

    public EfWalletRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<Wallet?> GetByCustomerIdWithLedgerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Wallets
            .AsNoTracking()
            .Include(w => w.LedgerEntries)
            .FirstOrDefaultAsync(w => w.UserId == customerId, cancellationToken);
    }

    public async Task<bool> CustomerHasWalletAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Wallets
            .AsNoTracking()
            .AnyAsync(w => w.UserId == customerId, cancellationToken);
    }

    public async Task<IReadOnlyList<LedgerEntry>> GetLedgerHistoryForCustomerAsync(
        Guid customerId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _db.LedgerEntries
            .AsNoTracking()
            .Where(e => e.Wallet != null && e.Wallet.UserId == customerId)
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<Wallet?> GetByCustomerIdForUpdateAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Wallets
            .Include(w => w.LedgerEntries)
            .Include(w => w.Holds)
            .FirstOrDefaultAsync(w => w.UserId == customerId, cancellationToken);
    }

    public async Task SaveAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        _db.ChangeTracker.DetectChanges();

        foreach (var entry in _db.ChangeTracker.Entries<WalletTopUp>())
        {
            if (entry.State == EntityState.Modified)
                entry.State = EntityState.Added;
        }

        foreach (var entry in _db.ChangeTracker.Entries<LedgerEntry>())
        {
            if (entry.State == EntityState.Modified)
                entry.State = EntityState.Added;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(
        Wallet wallet,
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(auditLog);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            _db.ChangeTracker.DetectChanges();

            foreach (var entry in _db.ChangeTracker.Entries<WalletTopUp>())
            {
                if (entry.State == EntityState.Modified)
                    entry.State = EntityState.Added;
            }

            foreach (var entry in _db.ChangeTracker.Entries<LedgerEntry>())
            {
                if (entry.State == EntityState.Modified)
                    entry.State = EntityState.Added;
            }

            _db.AuditLogs.Add(auditLog);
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
