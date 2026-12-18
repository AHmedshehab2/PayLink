using PayLink.Domain.Entities;

namespace PayLink.Application.Billers;

/// <summary>Persistence boundary used by biller catalog workflows.</summary>
public interface IBillerRepository
{
    Task<IReadOnlyList<Biller>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns an active service with its active biller, or null when unavailable.</summary>
    Task<BillerService?> GetActiveServiceAsync(
        Guid serviceId,
        CancellationToken cancellationToken = default);
}
