using PayLink.Application.Accounts.DTOs;
using PayLink.Application.Common.Exceptions;

namespace PayLink.Application.Accounts;

public sealed class LoginHandler : ILoginHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public LoginHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AuthResponseDto> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Email))
            throw new ApplicationValidationException("Email is required.");
        if (string.IsNullOrWhiteSpace(command.Password))
            throw new ApplicationValidationException("Password is required.");

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !_passwordHasher.VerifyPassword(command.Password, user.PasswordHash))
            throw new ApplicationUnauthorizedException("Invalid email or password.");

        if (user.IsBlockedAt(DateTimeOffset.UtcNow))
            throw new ApplicationForbiddenException("This account is currently blocked.");

        var walletId = await _userRepository.GetWalletIdByUserIdAsync(user.Id, cancellationToken);
        var token = _tokenService.GenerateToken(user, walletId);

        return new AuthResponseDto(
            token.AccessToken,
            token.ExpiresAt,
            user.Id,
            walletId,
            user.FullName,
            user.Email,
            user.Role,
            user.VerificationLevel,
            user.Status);
    }
}
