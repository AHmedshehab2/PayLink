using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Enums;
using PayLink.Domain.Entities;

namespace PayLink.Application.Accounts;

public sealed class VerifyCustomerHandler : IVerifyCustomerHandler
{
    private readonly IUserRepository _userRepository;

    public VerifyCustomerHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<CustomerVerificationDto> HandleAsync(
        VerifyCustomerCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.CustomerId == Guid.Empty || command.ApprovedByUserId == Guid.Empty)
            throw new ApplicationValidationException("Customer and approving user IDs are required.");

        var approver = await _userRepository.GetByIdAsync(command.ApprovedByUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Approving user was not found.");

        if (approver.Status != UserStatus.Active ||
            approver.Role is not (UserRole.Admin or UserRole.Support))
            throw new ApplicationForbiddenException("Only an active administrator or support user can approve verification.");

        var customer = await _userRepository.GetByIdAsync(command.CustomerId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Customer was not found.");

        if (customer.Role != UserRole.Customer || customer.Status != UserStatus.Active)
            throw new ApplicationValidationException("Only active customer accounts can be verified.");
        if (customer.VerificationLevel != VerificationLevel.Basic)
            throw new ApplicationConflictException("Only basic accounts can be upgraded to verified.");

        customer.Verify();
        var auditLog = new AuditLog(
            Guid.NewGuid(),
            approver.Id,
            approver.Role == UserRole.Admin ? AuditActorType.Admin : AuditActorType.Support,
            "CustomerVerified",
            nameof(User),
            customer.Id.ToString(),
            "Customer identity verification approved.",
            "{\"from\":\"Basic\",\"to\":\"Verified\"}");
        await _userRepository.SaveAsync(customer, auditLog, cancellationToken);

        return new CustomerVerificationDto(customer.Id, customer.VerificationLevel);
    }
}
