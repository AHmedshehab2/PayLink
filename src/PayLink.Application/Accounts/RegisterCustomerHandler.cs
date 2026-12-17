using System.Net.Mail;
using PayLink.Application.Accounts.DTOs;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts;

public sealed class RegisterCustomerHandler : IRegisterCustomerHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterCustomerHandler(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<CustomerAccountDto> HandleAsync(
        RegisterCustomerCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        Validate(command);

        var fullName = command.FullName.Trim();
        var phone = command.Phone.Trim();
        var email = command.Email.Trim().ToLowerInvariant();

        if (await _userRepository.ExistsByEmailOrPhoneAsync(email, phone, cancellationToken))
            throw new ApplicationConflictException("An account with this email or phone already exists.");

        var passwordHash = _passwordHasher.HashPassword(command.Password);
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new InvalidOperationException("The password hasher returned an empty hash.");

        var userId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var customer = new User(userId, fullName, phone, email, passwordHash, UserRole.Customer);
        var wallet = new Wallet(walletId, userId);

        await _userRepository.AddCustomerWithWalletAsync(customer, wallet, cancellationToken);

        return ToDto(customer, wallet.Id);
    }

    private static void Validate(RegisterCustomerCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.FullName) || command.FullName.Trim().Length > 200)
            throw new ApplicationValidationException("Full name is required and must not exceed 200 characters.");
        if (string.IsNullOrWhiteSpace(command.Phone) || command.Phone.Trim().Length > 32)
            throw new ApplicationValidationException("Phone is required and must not exceed 32 characters.");
        if (string.IsNullOrWhiteSpace(command.Email) || command.Email.Trim().Length > 200 ||
            !MailAddress.TryCreate(command.Email.Trim(), out _))
            throw new ApplicationValidationException("A valid email address of at most 200 characters is required.");
        if (string.IsNullOrWhiteSpace(command.Password))
            throw new ApplicationValidationException("Password is required.");
    }

    internal static CustomerAccountDto ToDto(User user, Guid walletId) => new(
        user.Id,
        walletId,
        user.FullName,
        user.Phone,
        user.Email,
        user.VerificationLevel,
        user.Status);
}
