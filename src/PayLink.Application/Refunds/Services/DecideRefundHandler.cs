using System.Text.Json;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Refunds.DTOs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Refunds;

public sealed class DecideRefundHandler : IDecideRefundHandler
{
    private readonly IRefundRepository _refundRepository;

    public DecideRefundHandler(IRefundRepository refundRepository)
    {
        _refundRepository = refundRepository;
    }

    public async Task<RefundRequestDto> HandleAsync(
        DecideRefundCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.ApproverId == Guid.Empty || command.RefundRequestId == Guid.Empty)
            throw new ApplicationValidationException("Approver and refund request ids are required.");
        if (string.IsNullOrWhiteSpace(command.Reason) || command.Reason.Trim().Length > 500)
            throw new ApplicationValidationException("A decision reason is required and must not exceed 500 characters.");

        var context = await _refundRepository.GetDecisionContextAsync(
            command.RefundRequestId, command.ApproverId, cancellationToken);
        if (context is null)
            throw new ApplicationNotFoundException("Refund request or approver was not found.");

        if (context.Approver.Status != UserStatus.Active
            || context.Approver.Role is not (UserRole.Support or UserRole.Admin))
            throw new ApplicationForbiddenException("Only an active Support or Admin user can decide a refund.");
        if (context.Request.Status != RefundStatus.Pending)
            throw new ApplicationConflictException("This refund request has already been decided.");

        if (command.Approve)
        {
            context.Request.Approve(context.Approver.Id);
            context.CustomerWallet.CreditRefund(
                context.Payment.TotalAmount,
                context.Payment.Id,
                context.Request.Id.ToString("N"),
                $"Approved refund for payment {context.Payment.Reference}.");
        }
        else
        {
            context.Request.Reject(context.Approver.Id);
        }

        var action = command.Approve ? "RefundApproved" : "RefundRejected";
        var audit = new AuditLog(
            Guid.NewGuid(),
            context.Approver.Id,
            context.Approver.Role == UserRole.Admin ? AuditActorType.Admin : AuditActorType.Support,
            action,
            nameof(RefundRequest),
            context.Request.Id.ToString(),
            command.Reason.Trim(),
            JsonSerializer.Serialize(new
            {
                paymentReference = context.Payment.Reference,
                refundAmount = command.Approve ? context.Payment.TotalAmount : 0m
            }));

        await _refundRepository.SaveDecisionAndEffectsAsync(
            context.Request, context.CustomerWallet, audit, cancellationToken);

        return RequestRefundHandler.ToDto(context.Request, context.Payment);
    }
}
