using PayLink.Domain.Enums;

namespace PayLink.Application.Payments;

public sealed record RequestRefundCommand(
    Guid PaymentId,
    Guid RequestedByUserId,
    string Reason);

public sealed record DecideRefundCommand(
    Guid RefundRequestId,
    Guid SupportUserId,
    bool Approve);

public sealed record RefundRequestDto(
    Guid Id,
    Guid PaymentId,
    Guid RequestedBy,
    Guid? ApprovedBy,
    string Reason,
    RefundStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

public interface IRequestRefundHandler
{
    Task<RefundRequestDto> HandleAsync(
        RequestRefundCommand command,
        CancellationToken cancellationToken = default);
}

public interface IDecideRefundHandler
{
    Task<RefundRequestDto> HandleAsync(
        DecideRefundCommand command,
        CancellationToken cancellationToken = default);
}
