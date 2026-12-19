using Microsoft.Extensions.Caching.Memory;
using ServiceHub.Web.Hubs;
using ServiceHub.Web.Services;

namespace ServiceHub.Web.Tests;

public class CacheAndRealtimeTests
{
    [Fact]
    public void Cache_catalog_invalidation_changes_the_cache_version()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cache = new ServiceCache(memoryCache);
        var firstVersion = cache.CatalogVersion;

        cache.InvalidatePublicCatalog();

        Assert.NotEqual(firstVersion, cache.CatalogVersion);
    }

    [Fact]
    public void SignalR_group_names_are_not_client_supplied()
    {
        Assert.Equal("booking-admin", BookingGroups.Administrators);
        Assert.Equal("booking-user-user-123", BookingGroups.User("user-123"));
        Assert.Equal("booking-provider-provider-456", BookingGroups.Provider("provider-456"));
    }

    [Fact]
    public void SignalR_connection_group_names_are_role_scoped()
    {
        Assert.StartsWith("booking-", BookingGroups.Administrators);
        Assert.StartsWith("booking-user-", BookingGroups.User("same-user"));
        Assert.StartsWith("booking-provider-", BookingGroups.Provider("same-provider"));
        Assert.NotEqual(BookingGroups.User("same-user"), BookingGroups.Provider("same-user"));
    }
}
