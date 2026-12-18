using PayLink.Domain.Entities;

namespace PayLink.Application.Notifications;

/// <summary>Infrastructure adapter that sends a notification through its selected channel.</summary>
public interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken cancellationToken = default);
}
