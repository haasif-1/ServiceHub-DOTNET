using Microsoft.Extensions.Caching.Memory;

namespace ServiceHub.Web.Services;

public sealed class ServiceCache
{
    public const string ActiveCategories = "servicehub:services:categories";
    public const string PublicCatalogPrefix = "servicehub:services:catalog:";
    public const string ServiceDetailsPrefix = "servicehub:services:details:";
    private const string CatalogVersionKey = "servicehub:services:catalog-version";

    private readonly IMemoryCache _cache;

    public ServiceCache(IMemoryCache cache)
    {
        _cache = cache;
    }

    public T GetOrCreate<T>(string key, Func<T> factory, TimeSpan lifetime)
    {
        return _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = lifetime;
            entry.SlidingExpiration = TimeSpan.FromMinutes(5);
            return factory();
        })!;
    }

    public Task<T> GetOrCreateAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan lifetime)
    {
        return _cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = lifetime;
            entry.SlidingExpiration = TimeSpan.FromMinutes(5);
            return await factory();
        })!;
    }

    public void InvalidatePublicCatalog()
    {
        _cache.Remove(ActiveCategories);
        _cache.Remove(CatalogVersionKey);
    }

    public void InvalidateService(long serviceId)
    {
        _cache.Remove($"{ServiceDetailsPrefix}{serviceId}");
        InvalidatePublicCatalog();
    }

    public string CatalogVersion =>
        _cache.GetOrCreate(CatalogVersionKey, entry =>
        {
            entry.Priority = CacheItemPriority.NeverRemove;
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
            return Guid.NewGuid().ToString("N");
        })!;
}
