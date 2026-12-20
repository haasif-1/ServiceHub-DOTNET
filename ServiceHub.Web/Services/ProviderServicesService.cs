using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Services;

/// <summary>
/// Domain service coordinating provider services business logic and repository interactions.
/// </summary>
public sealed class ProviderServicesService
{
    private readonly IProviderServiceRepository _repository;
    private readonly ServiceCache _cache;
    private readonly RedisCacheService? _redisCache;

    public ProviderServicesService(
        IProviderServiceRepository repository,
        ServiceCache cache,
        RedisCacheService? redisCache = null)
    {
        _repository = repository;
        _cache = cache;
        _redisCache = redisCache;
    }

    public Task<IReadOnlyList<ProviderServiceViewModel>> GetForProviderAsync(
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        return _repository.GetForProviderAsync(providerUserId, cancellationToken);
    }

    public Task<ProviderServiceViewModel?> GetByIdForProviderAsync(
        long id,
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        return _repository.GetByIdForProviderAsync(id, providerUserId, cancellationToken);
    }

    public async Task<long> CreateAsync(
        string providerUserId,
        ProviderServiceFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var id = await _repository.CreateForProviderAsync(providerUserId, model, cancellationToken);
        _cache.InvalidatePublicCatalog();
        if (_redisCache is not null)
            if (_redisCache is not null)
            {
                await _redisCache.RemoveAsync("servicehub:redis:catalog-version", cancellationToken);
            }
        return id;
    }

    public async Task<bool> UpdateForProviderAsync(
        long id,
        string providerUserId,
        ProviderServiceFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var updated = await _repository.UpdateForProviderAsync(id, providerUserId, model, cancellationToken);
        if (updated)
        {
            _cache.InvalidateService(id);
            if (_redisCache is not null)
            {
                await _redisCache.RemoveAsync("servicehub:redis:catalog-version", cancellationToken);
            }
        }
        return updated;
    }

    public async Task<bool> DeleteForProviderAsync(
        long id,
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        var deleted = await _repository.DeleteForProviderAsync(id, providerUserId, cancellationToken);
        if (deleted)
        {
            _cache.InvalidateService(id);
            if (_redisCache is not null)
            {
                await _redisCache.RemoveAsync("servicehub:redis:catalog-version", cancellationToken);
            }
        }
        return deleted;
    }
}
