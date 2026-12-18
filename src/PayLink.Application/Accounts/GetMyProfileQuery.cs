using PayLink.Application.Accounts.DTOs;

namespace PayLink.Application.Accounts;

public sealed record GetMyProfileQuery(Guid UserId);

public interface IGetMyProfileHandler
{
    Task<UserProfileDto> HandleAsync(
        GetMyProfileQuery query,
        CancellationToken cancellationToken = default);
}
