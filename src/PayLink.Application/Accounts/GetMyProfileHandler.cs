using PayLink.Application.Accounts.DTOs;
using PayLink.Application.Common.Exceptions;

namespace PayLink.Application.Accounts;

public sealed class GetMyProfileHandler : IGetMyProfileHandler
{
    private readonly IUserRepository _userRepository;

    public GetMyProfileHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserProfileDto> HandleAsync(
        GetMyProfileQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.UserId == Guid.Empty)
            throw new ApplicationValidationException("User ID is required.");

        var user = await _userRepository.GetByIdAsync(query.UserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("User account was not found.");

        var walletId = await _userRepository.GetWalletIdByUserIdAsync(user.Id, cancellationToken);

        return new UserProfileDto(
            user.Id,
            walletId,
            user.FullName,
            user.Phone,
            user.Email,
            user.Role,
            user.VerificationLevel,
            user.Status,
            user.GetDailyPaymentLimit());
    }
}
