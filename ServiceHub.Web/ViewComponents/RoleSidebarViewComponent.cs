using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.ViewComponents;

public sealed class RoleSidebarViewComponent : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Content(string.Empty);
        }

        return View(Build((ClaimsPrincipal)User));
    }

    public static RoleSidebarViewModel Build(ClaimsPrincipal user)
    {
        var role = UserProfileViewComponent.CurrentRole(user);
        IReadOnlyList<RoleSidebarLink> links = role switch
        {
            AppRoles.Admin =>
            [
                Link("Dashboard", "Admin", "Dashboard"),
                Link("Bookings", "AdminBookings", "Index"),
                Link("Providers", "AdminProviders", "Index")
            ],
            AppRoles.ServiceProvider =>
            [
                Link("Dashboard", "ServiceProvider", "Dashboard"),
                Link("My services", "ServiceProvider", "Services"),
                Link("Bookings", "ProviderBookings", "Index"),
                Link("Profile", "ServiceProvider", "Profile")
            ],
            _ =>
            [
                Link("Dashboard", "Customer", "Dashboard"),
                Link("Browse services", "Services", "Index"),
                Link("My bookings", "CustomerBookings", "Index")
            ]
        };

        return new RoleSidebarViewModel
        {
            Role = role,
            Links = links
        };
    }

    private static RoleSidebarLink Link(string text, string controller, string action)
    {
        return new RoleSidebarLink
        {
            Text = text,
            Controller = controller,
            Action = action
        };
    }
}
