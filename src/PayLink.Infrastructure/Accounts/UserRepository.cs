
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Accounts;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Accounts;

public sealed class UserRepository : IUserRepository
{
    private readonly PayLinkDbContext _context;

    public UserRepository(PayLinkDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsByEmailOrPhoneAsync(
        string normalizedEmail,
        string phone,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .AnyAsync(
                user => user.Email == normalizedEmail ||
                        user.Phone == phone,
                cancellationToken);
    }

    public async Task AddCustomerWithWalletAsync(
        User customer,
        Wallet wallet,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(wallet);

        if (wallet.UserId != customer.Id)
            throw new ArgumentException(
                "The wallet must belong to the supplied customer.",
                nameof(wallet));

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await _context.Users.AddAsync(customer, cancellationToken);
            await _context.Wallets.AddAsync(wallet, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<User?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(
                user => user.Id == userId,
                cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .FirstOrDefaultAsync(
                user => user.Email.ToLower() == normalizedEmail.ToLower(),
                cancellationToken);
    }

    public async Task<Guid?> GetWalletIdByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Wallets
            .AsNoTracking()
            .Where(wallet => wallet.UserId == userId)
            .Select(wallet => (Guid?)wallet.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var entry = _context.Entry(user);

        if (entry.State == EntityState.Detached)
            _context.Users.Update(user);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(
        User user,
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(auditLog);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var entry = _context.Entry(user);
            if (entry.State == EntityState.Detached)
                _context.Users.Update(user);

            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
