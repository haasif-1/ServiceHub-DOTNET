using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Services;

public sealed class ServiceHubClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        if (await UserManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            identity.AddClaim(new Claim(AppPermissions.PermissionClaimType, AppPermissions.ManageServices));
            identity.AddClaim(new Claim(AppPermissions.PermissionClaimType, AppPermissions.ManageBookings));
            identity.AddClaim(new Claim(AppPermissions.PermissionClaimType, AppPermissions.AssignProviders));
        }

        if (await UserManager.IsInRoleAsync(user, AppRoles.ServiceProvider))
        {
            identity.AddClaim(new Claim(AppPermissions.PermissionClaimType, AppPermissions.ManageServices));
            identity.AddClaim(new Claim(AppPermissions.PermissionClaimType, AppPermissions.ManageOwnBookings));
        }

        if (await UserManager.IsInRoleAsync(user, AppRoles.Customer))
        {
            identity.AddClaim(new Claim(AppPermissions.PermissionClaimType, AppPermissions.ManageOwnBookings));
        }

        return identity;
    }
}
