using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class Notification : BaseEntity
{
    public const int MaxRetries = 3;

    public Guid? PaymentId { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public string TemplateCode { get; private set; } = null!;
    public string Recipient { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public NotificationStatus Status { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    public Payment? Payment { get; private set; }
    public User? User { get; private set; }

    private Notification() { }

    public Notification(Guid id, Guid? paymentId, Guid userId, NotificationChannel channel, string templateCode, string recipient, string body)
        : base(id)
    {
        if (userId == Guid.Empty)
            throw new DomainValidationException("User id is required.");
        if (string.IsNullOrWhiteSpace(templateCode))
            throw new DomainValidationException("Template code is required.");
        if (string.IsNullOrWhiteSpace(recipient))
            throw new DomainValidationException("Recipient is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainValidationException("Notification body is required.");

        PaymentId = paymentId;
        UserId = userId;
        Channel = channel;
        TemplateCode = templateCode.Trim();
        Recipient = recipient.Trim();
        Body = body;
        Status = NotificationStatus.Pending;
        RetryCount = 0;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkSent()
    {
        Status = NotificationStatus.Sent;
        SentAt = DateTimeOffset.UtcNow;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
            throw new DomainValidationException("Failure error is required.");

        RetryCount++;
        LastError = error.Trim();

        // RetryCount counts failed delivery attempts. The initial send plus three retries
        // means the fourth failed attempt is the one that marks the notification undelivered.
        if (RetryCount > MaxRetries)
        {
            Status = NotificationStatus.Undelivered;
        }
        else
        {
            Status = NotificationStatus.Failed;
        }
    }
}
