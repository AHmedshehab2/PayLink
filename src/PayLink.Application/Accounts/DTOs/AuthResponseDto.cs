using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts.DTOs;

public sealed record AuthResponseDto(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid UserId,
    Guid? WalletId,
    string FullName,
    string Email,
    UserRole Role,
    VerificationLevel VerificationLevel,
    UserStatus Status);
