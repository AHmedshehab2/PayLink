using PayLink.Domain.Entities;

namespace PayLink.Application.Payments;

/// <summary>Read operations must restrict results to payments owned by the specified customer.</summary>
public interface IPaymentReadRepository
{
    Task<IReadOnlyList<Payment>> GetForCustomerAsync(
        Guid customerId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByReferenceForCustomerAsync(
        Guid customerId,
        string reference,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerEntry>> GetLedgerActionsForPaymentAsync(
        Guid customerId,
        Guid paymentId,
        CancellationToken cancellationToken = default);
}
