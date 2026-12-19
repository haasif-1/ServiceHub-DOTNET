using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Hubs;

[Authorize]
public sealed class BookingHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, BookingGroups.User(userId));

        if (Context.User?.IsInRole(AppRoles.Admin) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, BookingGroups.Administrators);
        }

        if (Context.User?.IsInRole(AppRoles.ServiceProvider) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, BookingGroups.Provider(userId));
        }

        await base.OnConnectedAsync();
    }
}
