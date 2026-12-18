using Microsoft.EntityFrameworkCore;
using PayLink.Application.Notifications;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Notifications;

public sealed class EfNotificationRepository :
    INotificationRepository,
    PayLink.Application.Notifications.Services.INotificationRepository
{
    private readonly PayLinkDbContext _db;

    public EfNotificationRepository(PayLinkDbContext db) => _db = db;

    public async Task<IReadOnlyList<Guid>> GetDispatchableNotificationIdsAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        if (batchSize is < 1 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(batchSize), "Batch size must be between 1 and 1000.");

        return await _db.Notifications
            .AsNoTracking()
            .Where(notification =>
                notification.Status == NotificationStatus.Pending ||
                (notification.Status == NotificationStatus.Failed &&
                 notification.RetryCount <= Notification.MaxRetries))
            .OrderBy(notification => notification.CreatedAt)
            .Select(notification => notification.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public Task<Notification?> GetForDispatchAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default) =>
        _db.Notifications.FirstOrDefaultAsync(notification =>
            notification.Id == notificationId &&
            (notification.Status == NotificationStatus.Pending ||
             (notification.Status == NotificationStatus.Failed &&
              notification.RetryCount <= Notification.MaxRetries)),
            cancellationToken);

    public async Task SaveAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Notification>> GetByUserIdAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
