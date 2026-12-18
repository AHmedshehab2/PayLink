using Microsoft.EntityFrameworkCore;
using PayLink.Application.Notifications;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Notifications;

public sealed class EfNotificationRepository : INotificationRepository
{
    private readonly PayLinkDbContext _db;

    public EfNotificationRepository(PayLinkDbContext db)
    {
        _db = db;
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
