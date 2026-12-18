using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts;

public sealed record VerifyCustomerCommand(Guid CustomerId, Guid ApprovedByUserId);

public sealed record CustomerVerificationDto(Guid CustomerId, VerificationLevel VerificationLevel);

public interface IVerifyCustomerHandler
{
    Task<CustomerVerificationDto> HandleAsync(
        VerifyCustomerCommand command,
        CancellationToken cancellationToken = default);
}
