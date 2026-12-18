using PayLink.Application.Wallets.DTOs;

namespace PayLink.Application.Wallets;

public sealed record GetWalletHistoryQuery(Guid CustomerId, int Page = 1, int PageSize = 20);

public interface IGetWalletHistoryHandler
{
    Task<IReadOnlyList<LedgerEntryDto>> HandleAsync(
        GetWalletHistoryQuery query,
        CancellationToken cancellationToken = default);
}
