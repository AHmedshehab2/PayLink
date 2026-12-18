using PayLink.Application.Auditing;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Auditing;

public sealed class EfAuditLogRepository : IAuditLogRepository
{
    private readonly PayLinkDbContext _db;

    public EfAuditLogRepository(PayLinkDbContext db) => _db = db;

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditLog);
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
