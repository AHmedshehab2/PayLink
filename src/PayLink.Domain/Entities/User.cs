using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; private set; } = null!;
    public string Phone { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public VerificationLevel VerificationLevel { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTimeOffset? BlockedUntil { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public Wallet? Wallet { get; private set; }

    private User() { } // For EF Core

    public User(Guid id, string fullName, string phone, string email, string passwordHash, UserRole role)
        : base(id)
    {
        SetFullName(fullName);
        SetPhone(phone);
        SetEmail(email);
        SetPasswordHash(passwordHash);

        Role = role;
        VerificationLevel = VerificationLevel.Basic;
        Status = UserStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Verify()
    {
        VerificationLevel = VerificationLevel.Verified;
        Touch();
    }

    public void Block(DateTimeOffset? until, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Block reason is required.");

        Status = UserStatus.Blocked;
        BlockedUntil = until;
        Touch();
    }

    public void Unblock()
    {
        Status = UserStatus.Active;
        BlockedUntil = null;
        Touch();
    }

    public bool IsBlockedAt(DateTimeOffset now)
    {
        if (Status != UserStatus.Blocked)
            return false;

        return !BlockedUntil.HasValue || BlockedUntil.Value > now;
    }

    public decimal GetDailyPaymentLimit()
    {
        return VerificationLevel == VerificationLevel.Verified ? 30_000m : 5_000m;
    }

    public void UpdateProfile(string fullName, string phone, string email)
    {
        SetFullName(fullName);
        SetPhone(phone);
        SetEmail(email);
        Touch();
    }

    private void SetFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainValidationException("Full name is required.");
        FullName = fullName.Trim();
    }

    private void SetPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            throw new DomainValidationException("Phone is required.");
        Phone = phone.Trim();
    }

    private void SetEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainValidationException("Email is required.");
        Email = email.Trim();
    }

    private void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainValidationException("Password hash is required.");
        PasswordHash = passwordHash;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}