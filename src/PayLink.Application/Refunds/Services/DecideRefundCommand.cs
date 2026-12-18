namespace PayLink.Application.Refunds;

public sealed record DecideRefundCommand(Guid ApproverId, Guid RefundRequestId, bool Approve, string Reason);

public interface IDecideRefundHandler
{
    Task<DTOs.RefundRequestDto> HandleAsync(
        DecideRefundCommand command,
        CancellationToken cancellationToken = default);
}
