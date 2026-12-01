using System.Security.Claims;
using CampusCare.Models;

namespace CampusCare.Helpers;

public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(value, out var id))
            throw new AppException(401, "Your session is invalid. Please log in again.");
        return id;
    }

    public static UserRole GetRole(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.Role)?.Value;
        if (!Enum.TryParse<UserRole>(value, out var role))
            throw new AppException(401, "Your session is invalid. Please log in again.");
        return role;
    }
}
