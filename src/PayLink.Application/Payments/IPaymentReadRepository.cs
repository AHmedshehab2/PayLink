using PayLink.Domain.Entities;

namespace PayLink.Application.Payments;

public sealed record BillerDailyTotalDto(
    string BillerCode,
    string BillerName,
    int TotalPayments,
    int CompletedPayments,
    int FailedOrRejectedPayments,
    decimal TotalBillAmount,
    decimal FeesEarned,
    decimal CommissionsPaid);

public sealed record DailyTotalsReportDto(
    DateOnly Date,
    int TotalPayments,
    decimal TotalFeesEarned,
    decimal TotalCommissionsPaid,
    IReadOnlyList<BillerDailyTotalDto> ByBiller);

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

    Task<Payment?> GetByReferenceWithHistoryAsync(
        string reference,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdWithWalletAsync(
        Guid paymentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Payment>> GetByCustomerUserIdAsync(
        Guid customerUserId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    Task<DailyTotalsReportDto> GetDailyTotalsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);
}
