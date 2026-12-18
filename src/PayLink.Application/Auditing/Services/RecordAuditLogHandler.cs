using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;

namespace PayLink.Application.Auditing;

public sealed class RecordAuditLogHandler : IRecordAuditLogHandler
{
    private const int MaximumDetailsLength = 10_000;
    private readonly IAuditLogRepository _auditLogRepository;

    public RecordAuditLogHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<AuditLogResult> HandleAsync(
        RecordAuditLogCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.ActorId == Guid.Empty)
            throw new ApplicationValidationException("Actor id cannot be empty.");
        if (string.IsNullOrWhiteSpace(command.Action) || command.Action.Trim().Length > 100)
            throw new ApplicationValidationException("Audit action is required and must not exceed 100 characters.");
        if (string.IsNullOrWhiteSpace(command.EntityType) || command.EntityType.Trim().Length > 100)
            throw new ApplicationValidationException("Entity type is required and must not exceed 100 characters.");
        if (string.IsNullOrWhiteSpace(command.EntityId) || command.EntityId.Trim().Length > 128)
            throw new ApplicationValidationException("Entity id is required and must not exceed 128 characters.");
        if (string.IsNullOrWhiteSpace(command.Reason) || command.Reason.Trim().Length > 500)
            throw new ApplicationValidationException("Audit reason is required and must not exceed 500 characters.");
        if (command.DetailsJson?.Length > MaximumDetailsLength)
            throw new ApplicationValidationException($"Audit details must not exceed {MaximumDetailsLength} characters.");

        var auditLog = new AuditLog(
            Guid.NewGuid(),
            command.ActorId,
            command.ActorType,
            command.Action,
            command.EntityType,
            command.EntityId,
            command.Reason,
            command.DetailsJson);

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        return new AuditLogResult(auditLog.Id, auditLog.OccurredAt);
    }
}
