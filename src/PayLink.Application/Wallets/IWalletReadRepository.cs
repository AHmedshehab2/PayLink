using PayLink.Domain.Entities;

namespace PayLink.Application.Wallets;

/// <summary>Read-only wallet data access. Every method is scoped by customer ID.</summary>
public interface IWalletReadRepository
{
    Task<Wallet?> GetByCustomerIdWithLedgerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    Task<bool> CustomerHasWalletAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns entries newest first, with a stable ID tie-breaker.</summary>
    Task<IReadOnlyList<LedgerEntry>> GetLedgerHistoryForCustomerAsync(
        Guid customerId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
}
