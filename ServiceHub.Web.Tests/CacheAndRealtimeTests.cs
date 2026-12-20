using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using ServiceHub.Web.Models;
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

    [Fact]
    public async Task Redis_cache_service_can_write_and_read_data()
    {
        var services = new ServiceCollection();
        services.AddDistributedMemoryCache();
        services.AddLogging();
        await using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<IDistributedCache>();
        var service = new RedisCacheService(cache, NullLogger<RedisCacheService>.Instance);

        await service.SetAsync("test-key", new { Name = "ServiceHub" }, TimeSpan.FromMinutes(1));
        var value = await service.GetAsync<TestCacheValue>("test-key");

        Assert.NotNull(value);
        Assert.Equal("ServiceHub", value.Name);
    }

    [Fact]
    public async Task Redis_cache_service_handles_unavailable_cache_gracefully()
    {
        var service = new RedisCacheService(
            new ThrowingDistributedCache(),
            NullLogger<RedisCacheService>.Instance);

        await service.SetAsync("test-key", "value", TimeSpan.FromMinutes(1));
        var value = await service.GetAsync<string>("test-key");

        Assert.Null(value);
    }

    [Fact]
    public void Authorization_policy_names_are_centralized()
    {
        Assert.Equal("AdminOnly", AuthorizationPolicies.AdminOnly);
        Assert.Equal("ManageServices", AuthorizationPolicies.ManageServices);
        Assert.Equal("AssignProviders", AuthorizationPolicies.AssignProviders);
        Assert.Equal("ManageOwnBookings", AuthorizationPolicies.ManageOwnBookings);
    }

    private sealed class TestCacheValue
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class ThrowingDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key) => throw new InvalidOperationException("Cache unavailable");
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("Cache unavailable");
        public void Refresh(string key) => throw new InvalidOperationException("Cache unavailable");
        public Task RefreshAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("Cache unavailable");
        public void Remove(string key) => throw new InvalidOperationException("Cache unavailable");
        public Task RemoveAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("Cache unavailable");
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            throw new InvalidOperationException("Cache unavailable");
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
            throw new InvalidOperationException("Cache unavailable");
    }
}
