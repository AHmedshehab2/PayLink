using PayLink.Application.Wallets.DTOs;
using PayLink.Domain.Enums;

namespace PayLink.Application.Wallets;

public sealed record TopUpWalletCommand(
    Guid CustomerId,
    Guid InitiatedByUserId,
    decimal Amount,
    TopUpMethod Method,
    string? ExternalReference = null);

public interface ITopUpWalletHandler
{
    Task<WalletTopUpDto> HandleAsync(
        TopUpWalletCommand command,
        CancellationToken cancellationToken = default);
}
