using Microsoft.EntityFrameworkCore;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Reconciliation;

public sealed class EfReconciliationRepository : IReconciliationRepository
{
    private readonly PayLinkDbContext _db;

    public EfReconciliationRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ReconciliationDiscrepancy>> GetDiscrepanciesAsync(
        DiscrepancyResolutionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ReconciliationDiscrepancies.AsNoTracking();

        if (status.HasValue)
            query = query.Where(d => d.ResolutionStatus == status.Value);

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .ToListAsync(cancellationToken);
    }
}
