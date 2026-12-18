using PayLink.Domain.Entities;

namespace PayLink.Application.Refunds;

public interface IRefundRepository
{
    Task<Payment?> GetPaymentForCustomerAsync(
        Guid customerId,
        string paymentReference,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Must enforce the one-refund-request-per-payment constraint atomically and throw
    /// ApplicationConflictException when a request already exists.
    /// </summary>
    Task AddRequestAsync(
        RefundRequest request,
        CancellationToken cancellationToken = default);

    Task<RefundDecisionContext?> GetDecisionContextAsync(
        Guid refundRequestId,
        Guid approverId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically saves the decision, ledger credit (if any), and required audit record. Must
    /// ensure only one concurrent decision can change a pending request and credit its wallet.
    /// </summary>
    Task SaveDecisionAndEffectsAsync(
        RefundRequest request,
        Wallet customerWallet,
        AuditLog auditLog,
        CancellationToken cancellationToken = default);
}

public sealed record RefundDecisionContext(
    RefundRequest Request,
    Payment Payment,
    Wallet CustomerWallet,
    User Approver);
