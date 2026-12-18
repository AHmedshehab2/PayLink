using Microsoft.EntityFrameworkCore;
using PayLink.Application.Wallets;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Wallets;

public sealed class WalletTopUpRepository : IWalletTopUpRepository
{
    private readonly PayLinkDbContext _context;

    public WalletTopUpRepository(PayLinkDbContext context)
    {
        _context = context;
    }

    public async Task<bool> CustomerHasWalletAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Wallets
            .AsNoTracking()
            .AnyAsync(w => w.UserId == customerId, cancellationToken);
    }

    public async Task<Wallet?> GetByCustomerIdForUpdateAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Wallets
            .Include(w => w.TopUps)
            .Include(w => w.LedgerEntries)
            .Include(w => w.Holds)
            .FirstOrDefaultAsync(
                w => w.UserId == customerId,
                cancellationToken);
    }

    public async Task SaveAsync(
        Wallet wallet,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallet);

        if (_context.Entry(wallet).State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                "The wallet must be loaded through this repository before it can be saved.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task SaveAsync(
        Wallet wallet,
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(auditLog);

        if (_context.Entry(wallet).State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                "The wallet must be loaded through this repository before it can be saved.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
