using PayLink.Application.Common.Exceptions;

namespace PayLink.Application.Notifications;

public sealed class GetMyNotificationsHandler : IGetMyNotificationsHandler
{
    private const int MaximumPageSize = 100;
    private readonly INotificationRepository _notificationRepository;

    public GetMyNotificationsHandler(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<IReadOnlyList<NotificationDto>> HandleAsync(
        Guid userId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ApplicationValidationException("User ID is required.");
        if (page < 1)
            throw new ApplicationValidationException("Page must be at least 1.");
        if (pageSize is < 1 or > MaximumPageSize)
            throw new ApplicationValidationException($"Page size must be between 1 and {MaximumPageSize}.");

        var skip = (page - 1) * pageSize;
        var items = await _notificationRepository.GetByUserIdAsync(userId, skip, pageSize, cancellationToken);

        return items.Select(n => new NotificationDto(
            n.Id,
            n.PaymentId,
            n.Channel,
            n.TemplateCode,
            n.Recipient,
            n.Body,
            n.Status,
            n.RetryCount,
            n.LastError,
            n.CreatedAt,
            n.SentAt)).ToArray();
    }
}
