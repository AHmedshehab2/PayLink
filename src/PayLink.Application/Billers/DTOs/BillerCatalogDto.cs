
namespace PayLink.Application.Billers.DTOs;

public sealed record BillerCatalogDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    bool IsActive,
    IReadOnlyList<BillerServiceCatalogDto> Services
);

public sealed record BillerServiceCatalogDto(
    Guid Id,
    string Code,
    string Name,
    System.Text.Json.JsonElement RequiredFields
);
