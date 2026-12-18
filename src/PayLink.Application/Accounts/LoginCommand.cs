using PayLink.Application.Accounts.DTOs;

namespace PayLink.Application.Accounts;

public sealed record LoginCommand(string Email, string Password);

public interface ILoginHandler
{
    Task<AuthResponseDto> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default);
}
