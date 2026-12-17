using PayLink.Application.Common.Exceptions;
using PayLink.Application.Wallets.DTOs;

namespace PayLink.Application.Wallets;

public sealed class GetWalletSummaryHandler : IGetWalletSummaryHandler
{
    private readonly IWalletReadRepository _walletRepository;

    public GetWalletSummaryHandler(IWalletReadRepository walletRepository)
    {
        _walletRepository = walletRepository;
    }

    public async Task<WalletSummaryDto> HandleAsync(
        GetWalletSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.CustomerId == Guid.Empty)
            throw new ApplicationValidationException("Customer ID is required.");

        var wallet = await _walletRepository.GetByCustomerIdWithLedgerAsync(
            query.CustomerId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Wallet was not found for this customer.");

        return new WalletSummaryDto(
            wallet.Id,
            wallet.Currency,
            wallet.GetAvailableBalance(),
            wallet.GetHeldBalance());
    }
}
