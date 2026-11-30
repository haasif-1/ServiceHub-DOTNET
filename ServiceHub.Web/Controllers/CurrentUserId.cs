using System.Security.Claims;

namespace ServiceHub.Web.Controllers;

internal static class CurrentUserId
{
    public static string Require(ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The authenticated user has no Identity user ID.");
    }
}
