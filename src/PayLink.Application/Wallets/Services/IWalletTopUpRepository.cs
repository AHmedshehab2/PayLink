using PayLink.Domain.Entities;

namespace PayLink.Application.Wallets;

public interface IWalletTopUpRepository
{
    Task<bool> CustomerHasWalletAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    Task<Wallet?> GetByCustomerIdForUpdateAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    /// <summary>Commits the wallet, top-up, ledger entry, and audit record together.</summary>
    Task SaveAsync(Wallet wallet, AuditLog auditLog, CancellationToken cancellationToken = default);
}
