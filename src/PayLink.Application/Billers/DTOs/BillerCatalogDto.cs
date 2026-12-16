
namespace PayLink.Application.Billers.DTOs;

public sealed record BillerCatalogDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    bool IsActive
);
