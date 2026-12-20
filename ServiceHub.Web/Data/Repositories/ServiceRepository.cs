using Dapper;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models.ViewModels;
using ServiceHub.Web.Services;

namespace ServiceHub.Web.Data.Repositories;

/// <summary>
/// Customer and admin reads of offered services. Provider-owned create/edit/delete stays in
/// <see cref="ProviderServiceRepository"/>.
/// </summary>
public sealed class ServiceRepository : IServiceRepository
{
    private const string PublicProviderJoin = """
        FROM ProviderServices ps
        INNER JOIN AspNetUsers u ON u.Id = ps.ProviderUserId
        INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
        INNER JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.NormalizedName = 'SERVICEPROVIDER'
        """;

    private const string PublicProviderFilter = """
        (u.LockoutEnd IS NULL OR u.LockoutEnd <= UTC_TIMESTAMP(6))
        """;

    private readonly IMySqlConnectionFactory _connectionFactory;
    private readonly ServiceCache _cache;
    private readonly RedisCacheService _redisCache;

    public ServiceRepository(
        IMySqlConnectionFactory connectionFactory,
        ServiceCache cache,
        RedisCacheService redisCache)
    {
        _connectionFactory = connectionFactory;
        _cache = cache;
        _redisCache = redisCache;
    }

    public async Task<ServiceCatalogPageViewModel> SearchServicesAsync(
        ServiceSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var version = await _redisCache.GetVersionAsync("servicehub:redis:catalog-version", cancellationToken);
        var key = $"{ServiceCache.PublicCatalogPrefix}{version}:{criteria.Page}:{criteria.PageSize}:{criteria.ActiveOnly}:{criteria.Category}:{criteria.Search}";
        var cached = await _redisCache.GetAsync<ServiceCatalogPageViewModel>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var result = await _cache.GetOrCreateAsync(
            key,
            () => SearchServicesUncachedAsync(criteria, cancellationToken),
            TimeSpan.FromMinutes(5));
        await _redisCache.SetAsync(key, result, TimeSpan.FromMinutes(5), cancellationToken);
        return result;
    }

    private async Task<ServiceCatalogPageViewModel> SearchServicesUncachedAsync(
        ServiceSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var page = QueryText.Page(criteria.Page);
        var pageSize = QueryText.PageSize(criteria.PageSize, 9);
        var search = QueryText.LikeTerm(criteria.Search);
        var category = string.IsNullOrWhiteSpace(criteria.Category) ? null : criteria.Category.Trim();
        var parameters = new
        {
            Search = search,
            Category = category,
            ActiveOnly = criteria.ActiveOnly ? 1 : 0,
            Take = pageSize,
            Skip = (page - 1) * pageSize
        };

        const string where = """
            WHERE (@ActiveOnly = 0 OR ps.IsActive = 1)
              AND (u.LockoutEnd IS NULL OR u.LockoutEnd <= UTC_TIMESTAMP(6))
              AND (@Search IS NULL OR ps.ServiceName LIKE CONCAT('%', @Search, '%') ESCAPE '\\')
              AND (@Category IS NULL OR ps.Category = @Category)
            """;

        var countSql = $"""
            SELECT COUNT(*)
            {PublicProviderJoin}
            {where};
            """;

        var pageSql = $"""
            SELECT ps.Id, ps.ServiceName, ps.Description, ps.Category, ps.Price,
                   ps.EstimatedDurationMinutes, ps.IsActive,
                   COALESCE(NULLIF(u.FullName, ''), u.Email, 'Service provider') AS ProviderName,
                   u.PhoneNumber AS ProviderPhone
            {PublicProviderJoin}
            {where}
            ORDER BY ps.ServiceName, ps.Id
            LIMIT @Take OFFSET @Skip;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var total = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        var services = await connection.QueryAsync<ServiceCatalogItemViewModel>(
            new CommandDefinition(pageSql, parameters, cancellationToken: cancellationToken));
        var categories = await GetActiveCategoriesAsync(connection, cancellationToken);

        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        return new ServiceCatalogPageViewModel
        {
            Search = criteria.Search,
            Category = category,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = totalPages,
            Services = services.AsList(),
            Categories = categories
        };
    }

    public async Task<ServiceCatalogItemViewModel?> GetServiceDetailsAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var version = await _redisCache.GetVersionAsync("servicehub:redis:catalog-version", cancellationToken);
        var key = $"{ServiceCache.ServiceDetailsPrefix}{id}:{version}";
        var cached = await _redisCache.GetAsync<ServiceCatalogItemViewModel>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var result = await _cache.GetOrCreateAsync(
            key,
            () => GetServiceDetailsUncachedAsync(id, cancellationToken),
            TimeSpan.FromMinutes(10));
        if (result is not null)
        {
            await _redisCache.SetAsync(key, result, TimeSpan.FromMinutes(10), cancellationToken);
        }
        return result;
    }

    private async Task<ServiceCatalogItemViewModel?> GetServiceDetailsUncachedAsync(
        long id,
        CancellationToken cancellationToken)
    {
        var sql = $"""
            SELECT ps.Id, ps.ServiceName, ps.Description, ps.Category, ps.Price,
                   ps.EstimatedDurationMinutes, ps.IsActive,
                   COALESCE(NULLIF(u.FullName, ''), u.Email, 'Service provider') AS ProviderName,
                   u.PhoneNumber AS ProviderPhone
            {PublicProviderJoin}
            WHERE ps.Id = @Id
              AND ps.IsActive = 1
              AND {PublicProviderFilter}
            LIMIT 1;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ServiceCatalogItemViewModel>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<ServiceCatalogItemViewModel>> GetServicesByProviderAsync(
        string providerUserId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT ps.Id, ps.ServiceName, ps.Description, ps.Category, ps.Price,
                   ps.EstimatedDurationMinutes, ps.IsActive,
                   COALESCE(NULLIF(u.FullName, ''), u.Email, 'Service provider') AS ProviderName,
                   u.PhoneNumber AS ProviderPhone
            FROM ProviderServices ps
            INNER JOIN AspNetUsers u ON u.Id = ps.ProviderUserId
            WHERE ps.ProviderUserId = @ProviderUserId
              AND (@ActiveOnly = 0 OR ps.IsActive = 1)
            ORDER BY ps.ServiceName, ps.Id;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var services = await connection.QueryAsync<ServiceCatalogItemViewModel>(
            new CommandDefinition(
                sql,
                new { ProviderUserId = providerUserId, ActiveOnly = activeOnly ? 1 : 0 },
                cancellationToken: cancellationToken));
        return services.AsList();
    }

    public async Task<IReadOnlyList<ServiceCatalogItemViewModel>> GetServicesByCategoryAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        var page = await SearchServicesAsync(
            new ServiceSearchCriteria
            {
                Category = category,
                Page = 1,
                PageSize = 50,
                ActiveOnly = true
            },
            cancellationToken);
        return page.Services;
    }

    public async Task<IReadOnlyList<string>> GetActiveCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        var version = await _redisCache.GetVersionAsync("servicehub:redis:catalog-version", cancellationToken);
        var key = $"{ServiceCache.ActiveCategories}:{version}";
        var cached = await _redisCache.GetAsync<IReadOnlyList<string>>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var result = await GetActiveCategoriesAsync(connection, cancellationToken);
        await _redisCache.SetAsync(key, result, TimeSpan.FromMinutes(10), cancellationToken);
        return result;
    }

    public async Task<int> CountActiveAsync(CancellationToken cancellationToken = default)
    {
        var sql = $"""
            SELECT COUNT(*)
            {PublicProviderJoin}
            WHERE ps.IsActive = 1
              AND {PublicProviderFilter};
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task<bool> SetActiveStatusAsync(
        long id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE ProviderServices
            SET IsActive = @IsActive,
                UpdatedAtUtc = UTC_TIMESTAMP(6)
            WHERE Id = @Id;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id, IsActive = isActive }, cancellationToken: cancellationToken));
        if (affected == 1)
        {
            await _redisCache.RemoveAsync("servicehub:redis:catalog-version", cancellationToken);
            _cache.InvalidateService(id);
        }
        return affected == 1;
    }

    private static async Task<IReadOnlyList<string>> GetActiveCategoriesAsync(
        System.Data.Common.DbConnection connection,
        CancellationToken cancellationToken)
    {
        var sql = $"""
            SELECT DISTINCT ps.Category
            {PublicProviderJoin}
            WHERE ps.IsActive = 1
              AND {PublicProviderFilter}
            ORDER BY ps.Category;
            """;

        var categories = await connection.QueryAsync<string>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
        return categories.AsList();
    }
}
