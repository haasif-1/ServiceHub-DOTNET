using System.Security.Claims;
using System.Security.Principal;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.ViewComponents;

public sealed class UserProfileViewComponent : ViewComponent
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserProfileViewComponent(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Content(string.Empty);
        }

        var account = await _userManager.GetUserAsync(HttpContext.User);
        return View(new UserProfileSummaryViewModel
        {
            DisplayName = account?.FullName ?? account?.Email ?? User.Identity.Name ?? "Account",
            Role = CurrentRole(UserClaims),
            MemberSinceUtc = account?.CreatedAtUtc
        });
    }

    private ClaimsPrincipal UserClaims => (ClaimsPrincipal)User;

    public static string CurrentRole(IPrincipal user)
    {
        if (user.IsInRole(AppRoles.Admin))
        {
            return AppRoles.Admin;
        }

        if (user.IsInRole(AppRoles.ServiceProvider))
        {
            return AppRoles.ServiceProvider;
        }

        if (user.IsInRole(AppRoles.Customer))
        {
            return AppRoles.Customer;
        }

        return "User";
    }
}
