using PayLink.Application.Common.Exceptions;
using PayLink.Application.Wallets.DTOs;

namespace PayLink.Application.Wallets;

public sealed class GetWalletHistoryHandler : IGetWalletHistoryHandler
{
    private const int MaximumPageSize = 100;
    private readonly IWalletReadRepository _walletRepository;

    public GetWalletHistoryHandler(IWalletReadRepository walletRepository)
    {
        _walletRepository = walletRepository;
    }

    public async Task<IReadOnlyList<LedgerEntryDto>> HandleAsync(
        GetWalletHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.CustomerId == Guid.Empty)
            throw new ApplicationValidationException("Customer ID is required.");
        if (query.Page < 1)
            throw new ApplicationValidationException("Page must be at least 1.");
        if (query.PageSize is < 1 or > MaximumPageSize)
            throw new ApplicationValidationException($"Page size must be between 1 and {MaximumPageSize}.");
        if (query.Page - 1 > int.MaxValue / query.PageSize)
            throw new ApplicationValidationException("Page is too large.");

        if (!await _walletRepository.CustomerHasWalletAsync(query.CustomerId, cancellationToken))
            throw new ApplicationNotFoundException("Wallet was not found for this customer.");

        var skip = (query.Page - 1) * query.PageSize;
        var entries = await _walletRepository.GetLedgerHistoryForCustomerAsync(
            query.CustomerId, skip, query.PageSize, cancellationToken);

        return entries.Select(entry => new LedgerEntryDto(
            entry.Id,
            entry.PaymentId,
            entry.EntryType,
            entry.BalanceBucket,
            entry.Amount,
            entry.Reference,
            entry.Description,
            entry.CreatedAt)).ToArray();
    }
}
