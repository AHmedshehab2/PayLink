using PayLink.Domain.Entities;

namespace PayLink.Application.Auditing;

public interface IAuditLogRepository
{
    /// <summary>Appends an immutable audit entry; existing audit entries must never be overwritten.</summary>
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
}
