using PayLink.Application.Wallets.DTOs;

namespace PayLink.Application.Wallets;

public sealed record GetWalletSummaryQuery(Guid CustomerId);

public interface IGetWalletSummaryHandler
{
    Task<WalletSummaryDto> HandleAsync(
        GetWalletSummaryQuery query,
        CancellationToken cancellationToken = default);
}
