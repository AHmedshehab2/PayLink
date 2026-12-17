using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts.DTOs;

public sealed record CustomerAccountDto(
    Guid UserId,
    Guid WalletId,
    string FullName,
    string Phone,
    string Email,
    VerificationLevel VerificationLevel,
    UserStatus Status);
