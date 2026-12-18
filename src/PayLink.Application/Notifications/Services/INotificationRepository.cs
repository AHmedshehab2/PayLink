using PayLink.Domain.Entities;

namespace PayLink.Application.Notifications;

public interface INotificationRepository
{
    Task<IReadOnlyList<Guid>> GetDispatchableNotificationIdsAsync(
        int batchSize,
        CancellationToken cancellationToken = default);

    /// <summary>Returns only pending or retryable failed notifications.</summary>
    Task<Notification?> GetForDispatchAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task SaveAsync(Notification notification, CancellationToken cancellationToken = default);
}
