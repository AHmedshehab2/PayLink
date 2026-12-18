using PayLink.Domain.Entities;

namespace PayLink.Application.Accounts;

public interface IUserRepository
{
    Task<bool> ExistsByEmailOrPhoneAsync(
        string normalizedEmail,
        string phone,
        CancellationToken cancellationToken = default);

    /// <summary>Persists the customer and their initial wallet atomically.</summary>
    Task AddCustomerWithWalletAsync(
        User customer,
        Wallet wallet,
        CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Commits the user update and immutable audit entry atomically.</summary>
    Task SaveAsync(User user, AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<Guid?> GetWalletIdByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task SaveAsync(User user, CancellationToken cancellationToken = default);
}
