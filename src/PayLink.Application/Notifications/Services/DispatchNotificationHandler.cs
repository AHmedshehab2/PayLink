using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Notifications;

public sealed class DispatchNotificationHandler : IDispatchNotificationHandler
{
    private const int MaximumErrorLength = 1000;
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationSender _notificationSender;

    public DispatchNotificationHandler(
        INotificationRepository notificationRepository,
        INotificationSender notificationSender)
    {
        _notificationRepository = notificationRepository;
        _notificationSender = notificationSender;
    }

    public async Task<NotificationDispatchResult> HandleAsync(
        DispatchNotificationCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.NotificationId == Guid.Empty)
            throw new ApplicationValidationException("Notification id is required.");

        var notification = await _notificationRepository.GetForDispatchAsync(
            command.NotificationId, cancellationToken)
            ?? throw new ApplicationNotFoundException("A pending notification was not found.");

        try
        {
            await _notificationSender.SendAsync(notification, cancellationToken);
            notification.MarkSent();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var error = exception.Message.Length > MaximumErrorLength
                ? exception.Message[..MaximumErrorLength]
                : exception.Message;
            notification.MarkFailed(string.IsNullOrWhiteSpace(error)
                ? "Notification delivery failed."
                : error);
        }

        await _notificationRepository.SaveAsync(notification, cancellationToken);
        return new NotificationDispatchResult(
            notification.Id,
            notification.Status,
            notification.RetryCount,
            notification.LastError);
    }
}
