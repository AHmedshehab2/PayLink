using PayLink.Domain.Entities;

namespace PayLink.Application.Billers;

/// <summary>Persistence boundary used by biller catalog and management workflows.</summary>
public interface IBillerRepository
{
    Task<IReadOnlyList<Biller>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns an active service with its active biller, or null when unavailable.</summary>
    Task<BillerService?> GetActiveServiceAsync(
        Guid serviceId,
        CancellationToken cancellationToken = default);
    Task<Biller?> GetByIdWithServicesAsync(Guid billerId, CancellationToken cancellationToken = default);

    Task<BillerService?> GetServiceByIdAsync(Guid billerServiceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task AddAsync(Biller biller, CancellationToken cancellationToken = default);

    Task AddServiceAsync(BillerService service, CancellationToken cancellationToken = default);

    Task SaveAsync(CancellationToken cancellationToken = default);
}
