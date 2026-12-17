using PayLink.Application.Accounts.DTOs;

namespace PayLink.Application.Accounts;

public sealed record RegisterCustomerCommand(
    string FullName,
    string Phone,
    string Email,
    string Password);

public interface IRegisterCustomerHandler
{
    Task<CustomerAccountDto> HandleAsync(
        RegisterCustomerCommand command,
        CancellationToken cancellationToken = default);
}
