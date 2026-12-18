using System.Security.Claims;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Enums;

namespace PayLink.API.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(raw, out var userId) || userId == Guid.Empty)
            throw new ApplicationUnauthorizedException("Authenticated user identity is missing.");

        return userId;
    }

    public static UserRole GetRequiredRole(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.Role)
            ?? principal.FindFirstValue("role");

        if (!Enum.TryParse<UserRole>(raw, ignoreCase: true, out var role))
            throw new ApplicationUnauthorizedException("Authenticated user role is missing.");

        return role;
    }
}
