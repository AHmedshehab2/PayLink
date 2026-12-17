using PayLink.Application.Billers.DTOs;
using System.Text.Json;

namespace PayLink.Application.Billers;

public sealed class GetActiveBillersHandler : IGetActiveBillersHandler
{
    private readonly IBillerRepository _billerRepository;

    public GetActiveBillersHandler(IBillerRepository billerRepository)
    {
        _billerRepository = billerRepository;
    }

    public async Task<IReadOnlyList<BillerCatalogDto>> HandleAsync(
        GetActiveBillersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var billers = await _billerRepository.GetActiveAsync(cancellationToken);

        return billers
            .Select(biller => new BillerCatalogDto(
                biller.Id,
                biller.Code,
                biller.Name,
                biller.Category.ToString(),
                biller.IsActive,
                biller.Services
                    .Where(service => service.IsActive)
                    .OrderBy(service => service.Name)
                    .Select(service => new BillerServiceCatalogDto(
                        service.Id,
                        service.Code,
                        service.Name,
                        JsonSerializer.Deserialize<JsonElement>(
                            string.IsNullOrWhiteSpace(service.RequiredFieldsJson)
                                ? "[]"
                                : service.RequiredFieldsJson)))
                    .ToArray()))
            .ToArray();
    }
}
