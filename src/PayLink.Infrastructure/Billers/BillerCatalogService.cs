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

    public async Task<Biller?> GetByIdWithServicesAsync(
        Guid billerId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Billers
            .Include(b => b.Services)
            .FirstOrDefaultAsync(b => b.Id == billerId, cancellationToken);
    }

    public async Task<BillerService?> GetServiceByIdAsync(
        Guid billerServiceId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.BillerServices
            .AsNoTracking()
            .Include(s => s.Biller)
            .FirstOrDefaultAsync(s => s.Id == billerServiceId, cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Billers
            .AsNoTracking()
            .AnyAsync(b => b.Code == code, cancellationToken);
    }

    public async Task AddAsync(Biller biller, CancellationToken cancellationToken = default)
    {
        _dbContext.Billers.Add(biller);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddServiceAsync(BillerService service, CancellationToken cancellationToken = default)
    {
        _dbContext.BillerServices.Add(service);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
