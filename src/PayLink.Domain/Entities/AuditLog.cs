using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class AuditLog : BaseEntity
{
    public Guid? ActorId { get; private set; }
    public AuditActorType ActorType { get; private set; }
    public string Action { get; private set; } = null!;
    public string EntityType { get; private set; } = null!;
    public string EntityId { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public string? DetailsJson { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    public User? Actor { get; private set; }

    private AuditLog() { }

    public AuditLog(
        Guid id,
        Guid? actorId,
        AuditActorType actorType,
        string action,
        string entityType,
        string entityId,
        string reason,
        string? detailsJson = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(action))
            throw new DomainValidationException("Audit action is required.");
        if (string.IsNullOrWhiteSpace(entityType))
            throw new DomainValidationException("Entity type is required.");
        if (string.IsNullOrWhiteSpace(entityId))
            throw new DomainValidationException("Entity id is required.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Reason is required.");

        ActorId = actorId;
        ActorType = actorType;
        Action = action.Trim();
        EntityType = entityType.Trim();
        EntityId = entityId.Trim();
        Reason = reason.Trim();
        DetailsJson = detailsJson;
        OccurredAt = DateTimeOffset.UtcNow;
    }
}