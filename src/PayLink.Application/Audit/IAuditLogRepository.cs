using PayLink.Domain.Entities;

namespace PayLink.Application.Audit;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetRecentAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
