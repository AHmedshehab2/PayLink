using PayLink.Domain.Entities;

namespace PayLink.Application.Payments;

public interface IRefundRequestRepository
{
    Task<RefundRequest?> GetByIdAsync(
        Guid refundRequestId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsForPaymentAsync(
        Guid paymentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RefundRequest refundRequest,
        CancellationToken cancellationToken = default);

    /// <summary>Saves the refund decision and optional wallet refund credit atomically.</summary>
    Task SaveDecisionAsync(
        RefundRequest refundRequest,
        Wallet? walletToCredit,
        AuditLog auditLog,
        CancellationToken cancellationToken = default);
}
