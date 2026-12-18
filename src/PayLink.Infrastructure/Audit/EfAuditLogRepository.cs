using Microsoft.EntityFrameworkCore;
using PayLink.Application.Audit;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Audit;

public sealed class EfAuditLogRepository :
    IAuditLogRepository,
    PayLink.Application.Auditing.IAuditLogRepository
{
    private readonly PayLinkDbContext _db;

    public EfAuditLogRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var skip = (Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100);
        var take = Math.Clamp(pageSize, 1, 100);

        return await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
