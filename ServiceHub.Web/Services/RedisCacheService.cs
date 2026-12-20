using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace ServiceHub.Web.Services;

public sealed class RedisCacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var bytes = await _cache.GetAsync(key, cancellationToken);
            return bytes is null
                ? default
                : JsonSerializer.Deserialize<T>(bytes);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Distributed cache read failed for key {CacheKey}.", key);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.SetAsync(
                key,
                JsonSerializer.SerializeToUtf8Bytes(value),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = lifetime
                },
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Distributed cache write failed for key {CacheKey}.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Distributed cache removal failed for key {CacheKey}.", key);
        }
    }

    public async Task<string> GetVersionAsync(
        string versionKey,
        CancellationToken cancellationToken = default)
    {
        var version = await GetAsync<string>(versionKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        version = Guid.NewGuid().ToString("N");
        await SetAsync(
            versionKey,
            version,
            TimeSpan.FromDays(7),
            cancellationToken);
        return version;
    }
}
