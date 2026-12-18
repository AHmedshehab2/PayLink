
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Billers;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Billers;

public sealed class BillerCatalogService : IBillerRepository
{
    private readonly PayLinkDbContext _dbContext;

    public BillerCatalogService(PayLinkDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Biller>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Billers
            .AsNoTracking()
            .Include(biller => biller.Services.Where(service => service.IsActive))
            .Where(biller => biller.IsActive)
            .OrderBy(biller => biller.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<BillerService?> GetActiveServiceAsync(
        Guid serviceId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.BillerServices
            .AsNoTracking()
            .Include(service => service.Biller)
            .Where(service => service.Id == serviceId
                && service.IsActive
                && service.Biller != null
                && service.Biller.IsActive)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
