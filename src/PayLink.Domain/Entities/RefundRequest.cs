using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class RefundRequest : BaseEntity
{
    public Guid PaymentId { get; private set; }
    public Guid RequestedBy { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public string Reason { get; private set; } = null!;
    public RefundStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    public Payment? Payment { get; private set; }
    public User? Requester { get; private set; }
    public User? Approver { get; private set; }

    private RefundRequest() { }

    public RefundRequest(Guid id, Guid paymentId, Guid requestedBy, string reason) : base(id)
    {
        if (paymentId == Guid.Empty)
            throw new DomainValidationException("Payment id is required.");
        if (requestedBy == Guid.Empty)
            throw new DomainValidationException("Requested by user id is required.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Refund reason is required.");

        PaymentId = paymentId;
        RequestedBy = requestedBy;
        Reason = reason.Trim();
        Status = RefundStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Approve(Guid approvedBy)
    {
        if (Status != RefundStatus.Pending)
            throw new DomainException("Only a pending refund request can be approved.");
        if (approvedBy == Guid.Empty)
            throw new DomainValidationException("Approver id is required.");

        ApprovedBy = approvedBy;
        Status = RefundStatus.Approved;
        DecidedAt = DateTimeOffset.UtcNow;
    }

    public void Reject(Guid approvedBy)
    {
        if (Status != RefundStatus.Pending)
            throw new DomainException("Only a pending refund request can be rejected.");
        if (approvedBy == Guid.Empty)
            throw new DomainValidationException("Approver id is required.");

        ApprovedBy = approvedBy;
        Status = RefundStatus.Rejected;
        DecidedAt = DateTimeOffset.UtcNow;
    }
}