using PayLink.Application.Billers.DTOs;

namespace PayLink.Application.Billers;

public sealed record GetActiveBillersQuery;

public interface IGetActiveBillersHandler
{
    Task<IReadOnlyList<BillerCatalogDto>> HandleAsync(
        GetActiveBillersQuery query,
        CancellationToken cancellationToken = default);
}
