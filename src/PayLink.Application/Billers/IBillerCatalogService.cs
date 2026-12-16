
using PayLink.Application.Billers.DTOs;

namespace PayLink.Application.Billers;

public interface IBillerCatalogService
{
    Task<IReadOnlyList<BillerCatalogDto>> GetActiveBillersAsync(
        CancellationToken cancellationToken = default
    );
}
