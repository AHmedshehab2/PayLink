using PayLink.Domain.Enums;

namespace PayLink.Application.Auditing;

public sealed record RecordAuditLogCommand(
    Guid? ActorId,
    AuditActorType ActorType,
    string Action,
    string EntityType,
    string EntityId,
    string Reason,
    string? DetailsJson = null);

public sealed record AuditLogResult(Guid Id, DateTimeOffset OccurredAt);

public interface IRecordAuditLogHandler
{
    Task<AuditLogResult> HandleAsync(
        RecordAuditLogCommand command,
        CancellationToken cancellationToken = default);
}
