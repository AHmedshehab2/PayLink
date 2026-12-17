
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Fees;
using PayLink.Infrastructure.Data;
using PayLink.Domain.Exceptions;

namespace PayLink.Infrastructure.Fees;

public sealed class FeeCalculationService : IFeeCalculationService
{
    private readonly PayLinkDbContext _context;

    public FeeCalculationService(PayLinkDbContext context)
    {
        _context = context;
    }

    public async Task<FeeCalculationResult> CalculateAsync(
        Guid billerServiceId,
        decimal billAmount,
        CancellationToken cancellationToken = default)
    {
        var service = await _context.BillerServices
            .AsNoTracking()
            .Include(x => x.Biller)
            .FirstOrDefaultAsync(
                x => x.Id == billerServiceId && x.IsActive,
                cancellationToken);

        if (service is null)
            throw new DomainValidationException(
                "Biller service was not found or is inactive.");

        if (service.Biller is null || !service.Biller.IsActive)
            throw new DomainValidationException(
                "Biller was not found or is inactive.");

        var fee = service.CalculateFee(billAmount);

        var now = DateTimeOffset.UtcNow;

        var promotionExists = await _context.Promotions
            .AsNoTracking()
            .AnyAsync(
                x => x.BillerId == service.BillerId
                    && x.IsActive
                    && x.StartDate <= now
                    && x.EndDate >= now,
                cancellationToken);

        if (promotionExists)
            return new FeeCalculationResult(0m, true);

        return new FeeCalculationResult(fee, false);
    }
}
