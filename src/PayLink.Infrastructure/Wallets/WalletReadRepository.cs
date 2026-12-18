
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Wallets;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Wallets;

public sealed class WalletReadRepository : IWalletReadRepository
{
    private readonly PayLinkDbContext _context;

    public WalletReadRepository(PayLinkDbContext context)
    {
        _context = context;
    }

    public async Task<Wallet?> GetByCustomerIdWithLedgerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Wallets
            .AsNoTracking()
            .Include(wallet => wallet.LedgerEntries)
            .FirstOrDefaultAsync(
                wallet => wallet.UserId == customerId,
                cancellationToken);
    }

    public async Task<bool> CustomerHasWalletAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Wallets
            .AsNoTracking()
            .AnyAsync(
                wallet => wallet.UserId == customerId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<LedgerEntry>>
        GetLedgerHistoryForCustomerAsync(
            Guid customerId,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
    {
        if (skip < 0)
            throw new ArgumentOutOfRangeException(nameof(skip));

        if (take <= 0)
            throw new ArgumentOutOfRangeException(nameof(take));

        return await _context.LedgerEntries
            .AsNoTracking()
            .Where(entry => entry.Wallet!.UserId == customerId)
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
