
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Billers;
using PayLink.Application.Billers.DTOs;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Billers;

public sealed class BillerCatalogService : IBillerCatalogService
{
    private readonly PayLinkDbContext _dbContext;

    public BillerCatalogService(PayLinkDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<BillerCatalogDto>> GetActiveBillersAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Billers
            .AsNoTracking()
            .Where(biller => biller.IsActive)
            .OrderBy(biller => biller.Name)
            .Select(biller => new BillerCatalogDto(
                biller.Id,
                biller.Code,
                biller.Name,
                biller.Category.ToString(),
                biller.IsActive
            ))
            .ToListAsync(cancellationToken);
    }
}
