using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts.DTOs;

public sealed record UserProfileDto(
    Guid UserId,
    Guid? WalletId,
    string FullName,
    string Phone,
    string Email,
    UserRole Role,
    VerificationLevel VerificationLevel,
    UserStatus Status,
    decimal DailyLimitEgp);
