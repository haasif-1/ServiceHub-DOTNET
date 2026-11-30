using Dapper;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Data.Repositories;

/// <summary>
/// Read-only provider account queries. Identity remains responsible for passwords and sign-in.
/// </summary>
public sealed class ProviderRepository : IProviderRepository
{
    private readonly IMySqlConnectionFactory _connectionFactory;

    public ProviderRepository(IMySqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task<ProviderDetailsViewModel?> GetProviderProfileAsync(
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        return GetProviderDetailsAsync(providerUserId, cancellationToken);
    }

    public async Task<ProviderDetailsViewModel?> GetProviderDetailsAsync(
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                u.Id AS UserId,
                COALESCE(NULLIF(u.FullName, ''), u.Email, 'Service provider') AS FullName,
                COALESCE(u.Email, '') AS Email,
                u.PhoneNumber,
                u.CreatedAtUtc,
                (u.LockoutEnd IS NOT NULL AND u.LockoutEnd > UTC_TIMESTAMP(6)) AS IsLockedOut,
                (SELECT COUNT(*) FROM ProviderServices ps WHERE ps.ProviderUserId = u.Id AND ps.IsActive = 1) AS ActiveServiceCount,
                (SELECT COUNT(*) FROM ProviderServices ps WHERE ps.ProviderUserId = u.Id) AS TotalServiceCount
            FROM AspNetUsers u
            INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
            INNER JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.NormalizedName = 'SERVICEPROVIDER'
            WHERE u.Id = @UserId
            LIMIT 1;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<ProviderDetailsViewModel>(
            new CommandDefinition(sql, new { UserId = providerUserId }, cancellationToken: cancellationToken));
    }

    public Task<IReadOnlyList<ProviderOptionViewModel>> GetActiveProvidersAsync(
        CancellationToken cancellationToken = default)
    {
        return QueryProvidersAsync(activeOnly: true, cancellationToken);
    }

    public Task<IReadOnlyList<ProviderOptionViewModel>> GetAllProvidersAsync(
        CancellationToken cancellationToken = default)
    {
        return QueryProvidersAsync(activeOnly: false, cancellationToken);
    }

    private async Task<IReadOnlyList<ProviderOptionViewModel>> QueryProvidersAsync(
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                u.Id AS UserId,
                COALESCE(NULLIF(u.FullName, ''), u.Email, 'Service provider') AS FullName,
                COALESCE(u.Email, '') AS Email,
                (SELECT COUNT(*) FROM ProviderServices ps WHERE ps.ProviderUserId = u.Id AND ps.IsActive = 1) AS ActiveServiceCount,
                (u.LockoutEnd IS NOT NULL AND u.LockoutEnd > UTC_TIMESTAMP(6)) AS IsLockedOut
            FROM AspNetUsers u
            INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
            INNER JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.NormalizedName = 'SERVICEPROVIDER'
            WHERE (@ActiveOnly = 0 OR u.LockoutEnd IS NULL OR u.LockoutEnd <= UTC_TIMESTAMP(6))
            ORDER BY FullName, u.Email;
            """;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var providers = await connection.QueryAsync<ProviderOptionViewModel>(
            new CommandDefinition(
                sql,
                new { ActiveOnly = activeOnly ? 1 : 0 },
                cancellationToken: cancellationToken));
        return providers.AsList();
    }
}
