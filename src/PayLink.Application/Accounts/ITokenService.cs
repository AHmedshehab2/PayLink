using PayLink.Domain.Entities;

namespace PayLink.Application.Accounts;

public sealed record AuthTokenResult(string AccessToken, DateTimeOffset ExpiresAt);

/// <summary>Issues signed authentication tokens for verified user identities.</summary>
public interface ITokenService
{
    AuthTokenResult GenerateToken(User user, Guid? walletId);
}
