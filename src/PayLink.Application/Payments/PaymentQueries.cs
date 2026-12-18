using PayLink.Domain.Enums;

namespace PayLink.Application.Payments;

public sealed record PaymentStateHistoryDto(
    string? FromState,
    string ToState,
    string EventName,
    string Reason,
    DateTimeOffset OccurredAt);

public sealed record PaymentDetailsDto(
    Guid Id,
    string Reference,
    Guid CustomerWalletId,
    Guid? AgentId,
    Guid BillerServiceId,
    string AccountIdentifier,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    decimal AgentCommission,
    PaymentStatus Status,
    string? FailureReason,
    string? BillerTxRef,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PaymentStateHistoryDto> History);

public sealed record PaymentSummaryDto(
    Guid Id,
    string Reference,
    Guid BillerServiceId,
    string AccountIdentifier,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    PaymentStatus Status,
    DateTimeOffset CreatedAt);

public sealed record GetPaymentByReferenceQuery(
    string Reference,
    Guid RequestingUserId,
    UserRole RequestingUserRole);

public sealed record GetCustomerPaymentsQuery(
    Guid CustomerUserId,
    int Page = 1,
    int PageSize = 20);

public sealed record GetDailyTotalsQuery(
    Guid AdminUserId,
    DateOnly Date);

public interface IGetPaymentByReferenceHandler
{
    Task<PaymentDetailsDto> HandleAsync(
        GetPaymentByReferenceQuery query,
        CancellationToken cancellationToken = default);
}

public interface IGetCustomerPaymentsHandler
{
    Task<IReadOnlyList<PaymentSummaryDto>> HandleAsync(
        GetCustomerPaymentsQuery query,
        CancellationToken cancellationToken = default);
}

public interface IGetDailyTotalsHandler
{
    Task<DailyTotalsReportDto> HandleAsync(
        GetDailyTotalsQuery query,
        CancellationToken cancellationToken = default);
}
