using Microsoft.AspNetCore.SignalR;
using ServiceHub.Web.Hubs;

namespace ServiceHub.Web.Services;

public sealed record BookingRealtimeEvent(long BookingId, string Status, string Event);

public sealed class BookingRealtimeNotifier
{
    private readonly IHubContext<BookingHub> _hub;

    public BookingRealtimeNotifier(IHubContext<BookingHub> hub)
    {
        _hub = hub;
    }

    public async Task NotifyAsync(
        string customerUserId,
        string? providerUserId,
        BookingRealtimeEvent update,
        CancellationToken cancellationToken = default)
    {
        var tasks = new List<Task>
        {
            _hub.Clients.Group(BookingGroups.User(customerUserId))
                .SendAsync("BookingUpdated", update, cancellationToken),
            _hub.Clients.Group(BookingGroups.Administrators)
                .SendAsync("BookingUpdated", update, cancellationToken)
        };

        if (!string.IsNullOrWhiteSpace(providerUserId))
        {
            tasks.Add(
                _hub.Clients.Group(BookingGroups.Provider(providerUserId))
                    .SendAsync("BookingUpdated", update, cancellationToken));
        }

        await Task.WhenAll(tasks);
    }
}
