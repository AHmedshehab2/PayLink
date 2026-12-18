using PayLink.Domain.Enums;

namespace PayLink.Application.Notifications;

public sealed record DispatchNotificationCommand(Guid NotificationId);

public sealed record NotificationDispatchResult(
    Guid NotificationId,
    NotificationStatus Status,
    int RetryCount,
    string? LastError);

public interface IDispatchNotificationHandler
{
    Task<NotificationDispatchResult> HandleAsync(
        DispatchNotificationCommand command,
        CancellationToken cancellationToken = default);
}
