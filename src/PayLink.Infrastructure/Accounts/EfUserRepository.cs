using Microsoft.EntityFrameworkCore;
using PayLink.Application.Accounts;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Accounts;

public sealed class EfUserRepository : IUserRepository
{
    private readonly PayLinkDbContext _db;

    public EfUserRepository(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<bool> ExistsByEmailOrPhoneAsync(
        string normalizedEmail,
        string phone,
        CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .AsNoTracking()
            .AnyAsync(
                u => u.Email.ToLower() == normalizedEmail || u.Phone == phone,
                cancellationToken);
    }

    public async Task AddCustomerWithWalletAsync(
        User customer,
        Wallet wallet,
        CancellationToken cancellationToken = default)
    {
        _db.Users.Add(customer);
        _db.Wallets.Add(wallet);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);
    }

    public async Task<Guid?> GetWalletIdByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _db.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => (Guid?)w.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(
        User user,
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(auditLog);
        _db.AuditLogs.Add(auditLog);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
