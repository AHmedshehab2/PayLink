using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Notifications;

public sealed record NotificationDto(
    Guid Id,
    Guid? PaymentId,
    NotificationChannel Channel,
    string TemplateCode,
    string Recipient,
    string Body,
    NotificationStatus Status,
    int RetryCount,
    string? LastError,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt);

public interface INotificationRepository
{
    Task<IReadOnlyList<Guid>> GetDispatchableNotificationIdsAsync(
        int batchSize,
        CancellationToken cancellationToken = default);

    Task<Notification?> GetForDispatchAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task SaveAsync(Notification notification, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetByUserIdAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
}

public interface IGetMyNotificationsHandler
{
    Task<IReadOnlyList<NotificationDto>> HandleAsync(
        Guid userId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}
