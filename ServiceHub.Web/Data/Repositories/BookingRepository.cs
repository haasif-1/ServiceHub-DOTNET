using Dapper;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Data.Repositories;

/// <summary>
/// Booking persistence. Price and provider id are copied from the service row inside a transaction.
/// </summary>
public sealed class BookingRepository : DapperGenericRepository<Booking, long>, IBookingRepository
{
    private const string SummaryFrom = """
        FROM Bookings b
        INNER JOIN ProviderServices ps ON ps.Id = b.ServiceId
        INNER JOIN AspNetUsers cu ON cu.Id = b.CustomerUserId
        INNER JOIN AspNetUsers pu ON pu.Id = b.ProviderUserId
        """;

    private const string SummaryColumns = """
        b.Id,
        b.ServiceId,
        ps.ServiceName,
        COALESCE(NULLIF(cu.FullName, ''), cu.Email, 'Customer') AS CustomerName,
        COALESCE(NULLIF(pu.FullName, ''), pu.Email, 'Provider') AS ProviderName,
        b.BookingDate,
        b.PreferredTime,
        b.City,
        b.PriceSnapshot,
        b.Status,
        b.CreatedAtUtc
        """;

    private const string DetailColumns = """
        b.CustomerAddress,
        b.CustomerNotes,
        cu.PhoneNumber AS CustomerPhone,
        pu.PhoneNumber AS ProviderPhone,
        ps.Category,
        ps.EstimatedDurationMinutes,
        b.UpdatedAtUtc
        """;

    public BookingRepository(IMySqlConnectionFactory connectionFactory)
        : base(connectionFactory, "Bookings", "Id")
    {
    }

    public override async Task<long> InsertAsync(Booking entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO Bookings
                (CustomerUserId, ServiceId, ProviderUserId, BookingDate, PreferredTime,
                 CustomerAddress, City, CustomerNotes, PriceSnapshot, Status, CreatedAtUtc, UpdatedAtUtc)
            VALUES
                (@CustomerUserId, @ServiceId, @ProviderUserId, @BookingDate, @PreferredTime,
                 @CustomerAddress, @City, @CustomerNotes, @PriceSnapshot, @Status, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6));
            SELECT LAST_INSERT_ID();
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                sql,
                new
                {
                    entity.CustomerUserId,
                    entity.ServiceId,
                    entity.ProviderUserId,
                    BookingDate = entity.BookingDate.Date,
                    entity.PreferredTime,
                    entity.CustomerAddress,
                    entity.City,
                    entity.CustomerNotes,
                    entity.PriceSnapshot,
                    entity.Status
                },
                cancellationToken: cancellationToken));
    }

    public override async Task<bool> UpdateAsync(Booking entity, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE Bookings
            SET BookingDate = @BookingDate,
                PreferredTime = @PreferredTime,
                CustomerAddress = @CustomerAddress,
                City = @City,
                CustomerNotes = @CustomerNotes,
                Status = @Status,
                UpdatedAtUtc = UTC_TIMESTAMP(6)
            WHERE Id = @Id;
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    entity.Id,
                    BookingDate = entity.BookingDate.Date,
                    entity.PreferredTime,
                    entity.CustomerAddress,
                    entity.City,
                    entity.CustomerNotes,
                    entity.Status
                },
                cancellationToken: cancellationToken));
        return affected == 1;
    }

    public Task<BookingCreateOutcome> CreateBookingAsync(
        NewBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        return ExecuteInTransactionAsync(async (connection, transaction) =>
        {
            const string serviceSql = """
                SELECT Id, ProviderUserId, Price
                FROM ProviderServices
                WHERE Id = @ServiceId AND IsActive = 1
                LIMIT 1
                FOR UPDATE;
                """;

            var service = await connection.QuerySingleOrDefaultAsync<ServicePriceRow>(
                new CommandDefinition(
                    serviceSql,
                    new { request.ServiceId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (service is null || string.IsNullOrWhiteSpace(service.ProviderUserId))
            {
                return BookingCreateOutcome.Fail("service_unavailable");
            }

            const string providerSql = """
                SELECT COUNT(*)
                FROM AspNetUsers u
                INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
                INNER JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.NormalizedName = 'SERVICEPROVIDER'
                WHERE u.Id = @ProviderUserId
                  AND (u.LockoutEnd IS NULL OR u.LockoutEnd <= UTC_TIMESTAMP(6));
                """;

            var providerCount = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    providerSql,
                    new { service.ProviderUserId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (providerCount != 1)
            {
                return BookingCreateOutcome.Fail("service_unavailable");
            }

            const string duplicateSql = """
                SELECT COUNT(*)
                FROM Bookings
                WHERE CustomerUserId = @CustomerUserId
                  AND ServiceId = @ServiceId
                  AND BookingDate = @BookingDate
                  AND PreferredTime = @PreferredTime
                  AND Status IN ('Pending', 'Assigned', 'Accepted', 'InProgress');
                """;

            var duplicates = await connection.ExecuteScalarAsync<int>(
                new CommandDefinition(
                    duplicateSql,
                    new
                    {
                        request.CustomerUserId,
                        request.ServiceId,
                        BookingDate = request.BookingDate.Date,
                        request.PreferredTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            if (duplicates > 0)
            {
                return BookingCreateOutcome.Fail("duplicate");
            }

            const string insertSql = """
                INSERT INTO Bookings
                    (CustomerUserId, ServiceId, ProviderUserId, BookingDate, PreferredTime,
                     CustomerAddress, City, CustomerNotes, PriceSnapshot, Status, CreatedAtUtc, UpdatedAtUtc)
                VALUES
                    (@CustomerUserId, @ServiceId, @ProviderUserId, @BookingDate, @PreferredTime,
                     @CustomerAddress, @City, @CustomerNotes, @PriceSnapshot, 'Pending', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6));
                SELECT LAST_INSERT_ID();
                """;

            var id = await connection.ExecuteScalarAsync<long>(
                new CommandDefinition(
                    insertSql,
                    new
                    {
                        request.CustomerUserId,
                        request.ServiceId,
                        service.ProviderUserId,
                        BookingDate = request.BookingDate.Date,
                        request.PreferredTime,
                        request.CustomerAddress,
                        request.City,
                        request.CustomerNotes,
                        PriceSnapshot = service.Price
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            return BookingCreateOutcome.Success(id, request.CustomerUserId, service.ProviderUserId);
        }, cancellationToken);
    }

    public Task<BookingDetailsViewModel?> GetBookingByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return GetDetailsAsync("b.Id = @Id", new { Id = id }, cancellationToken);
    }

    public async Task<BookingOwnership?> GetOwnershipAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT CustomerUserId, ProviderUserId, Status
            FROM Bookings
            WHERE Id = @Id
            LIMIT 1;
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<BookingOwnership>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public Task<BookingDetailsViewModel?> GetCustomerBookingAsync(
        long id,
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        return GetDetailsAsync(
            "b.Id = @Id AND b.CustomerUserId = @CustomerUserId",
            new { Id = id, CustomerUserId = customerUserId },
            cancellationToken);
    }

    public Task<BookingDetailsViewModel?> GetProviderBookingAsync(
        long id,
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        return GetDetailsAsync(
            "b.Id = @Id AND b.ProviderUserId = @ProviderUserId",
            new { Id = id, ProviderUserId = providerUserId },
            cancellationToken);
    }

    public Task<BookingListPageViewModel> GetCustomerBookingsAsync(
        string customerUserId,
        BookingListQuery query,
        CancellationToken cancellationToken = default)
    {
        return QueryPageAsync("b.CustomerUserId = @OwnerId", customerUserId, query, cancellationToken);
    }

    public Task<BookingListPageViewModel> GetProviderBookingsAsync(
        string providerUserId,
        BookingListQuery query,
        CancellationToken cancellationToken = default)
    {
        return QueryPageAsync("b.ProviderUserId = @OwnerId", providerUserId, query, cancellationToken);
    }

    public Task<BookingListPageViewModel> GetAllBookingsAsync(
        BookingListQuery query,
        CancellationToken cancellationToken = default)
    {
        return QueryPageAsync("1 = 1", null, query, cancellationToken);
    }

    public Task<StatusUpdateOutcome> UpdateProviderStatusAsync(
        long id,
        string providerUserId,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        if (newStatus is not (BookingStatuses.Accepted or BookingStatuses.Rejected
            or BookingStatuses.InProgress or BookingStatuses.Completed))
        {
            return Task.FromResult(StatusUpdateOutcome.Fail("invalid_transition"));
        }

        return ExecuteInTransactionAsync(async (connection, transaction) =>
        {
            const string currentSql = """
                SELECT Status, CustomerUserId, ProviderUserId
                FROM Bookings
                WHERE Id = @Id AND ProviderUserId = @ProviderUserId
                LIMIT 1
                FOR UPDATE;
                """;

            var current = await connection.QuerySingleOrDefaultAsync<BookingStatusRow>(
                new CommandDefinition(
                    currentSql,
                    new { Id = id, ProviderUserId = providerUserId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (current is null)
            {
                return StatusUpdateOutcome.Fail("not_found");
            }

            if (!BookingStatuses.CanProviderSet(current.Status, newStatus))
            {
                return StatusUpdateOutcome.Fail("invalid_transition");
            }

            const string updateSql = """
                UPDATE Bookings
                SET Status = @NewStatus,
                    UpdatedAtUtc = UTC_TIMESTAMP(6)
                WHERE Id = @Id
                  AND ProviderUserId = @ProviderUserId
                  AND Status = @CurrentStatus;
                """;

            var affected = await connection.ExecuteAsync(
                new CommandDefinition(
                    updateSql,
                    new
                    {
                        Id = id,
                        ProviderUserId = providerUserId,
                        NewStatus = newStatus,
                        CurrentStatus = current.Status
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            return affected == 1
                ? StatusUpdateOutcome.Success(current.CustomerUserId, current.ProviderUserId)
                : StatusUpdateOutcome.Fail("conflict");
        }, cancellationToken);
    }

    public Task<StatusUpdateOutcome> CancelForCustomerAsync(
        long id,
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteInTransactionAsync(async (connection, transaction) =>
        {
            const string currentSql = """
                SELECT Status, CustomerUserId, ProviderUserId
                FROM Bookings
                WHERE Id = @Id AND CustomerUserId = @CustomerUserId
                LIMIT 1
                FOR UPDATE;
                """;

            var current = await connection.QuerySingleOrDefaultAsync<BookingStatusRow>(
                new CommandDefinition(
                    currentSql,
                    new { Id = id, CustomerUserId = customerUserId },
                    transaction,
                    cancellationToken: cancellationToken));

            if (current is null)
            {
                return StatusUpdateOutcome.Fail("not_found");
            }

            if (!BookingStatuses.CanCustomerCancel(current.Status))
            {
                return StatusUpdateOutcome.Fail("invalid_transition");
            }

            const string updateSql = """
                UPDATE Bookings
                SET Status = 'Cancelled',
                    UpdatedAtUtc = UTC_TIMESTAMP(6)
                WHERE Id = @Id
                  AND CustomerUserId = @CustomerUserId
                  AND Status = @CurrentStatus;
                """;

            var affected = await connection.ExecuteAsync(
                new CommandDefinition(
                    updateSql,
                    new { Id = id, CustomerUserId = customerUserId, CurrentStatus = current.Status },
                    transaction,
                    cancellationToken: cancellationToken));

            return affected == 1
                ? StatusUpdateOutcome.Success(current.CustomerUserId, current.ProviderUserId)
                : StatusUpdateOutcome.Fail("conflict");
        }, cancellationToken);
    }

    public async Task<bool> AssignProviderAsync(
        long id,
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE Bookings b
            INNER JOIN AspNetUsers u ON u.Id = @ProviderUserId
            INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
            INNER JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.NormalizedName = 'SERVICEPROVIDER'
            SET b.ProviderUserId = @ProviderUserId,
                b.Status = 'Assigned',
                b.UpdatedAtUtc = UTC_TIMESTAMP(6)
            WHERE b.Id = @Id
              AND b.Status IN ('Pending', 'Assigned')
              AND (u.LockoutEnd IS NULL OR u.LockoutEnd <= UTC_TIMESTAMP(6));
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { Id = id, ProviderUserId = providerUserId },
                cancellationToken: cancellationToken));
        return affected == 1;
    }

    public async Task<IReadOnlyList<BookingSummaryViewModel>> GetRecentAsync(
        string role,
        string userId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(take, 1, 10);
        var (ownerSql, ownerId) = OwnerFilter(role, userId);
        var sql = $"""
            SELECT {SummaryColumns}
            {SummaryFrom}
            WHERE {ownerSql}
            ORDER BY b.CreatedAtUtc DESC, b.Id DESC
            LIMIT @Take;
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var rows = await connection.QueryAsync<BookingSummaryViewModel>(
            new CommandDefinition(sql, new { OwnerId = ownerId, Take = limit }, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<DashboardStatisticsViewModel> GetStatisticsAsync(
        string role,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var model = new DashboardStatisticsViewModel
        {
            Role = role,
            IsAvailable = true
        };

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        if (role == AppRoles.Admin)
        {
            const string sql = """
                SELECT
                    (SELECT COUNT(*) FROM AspNetUserRoles ur
                        INNER JOIN AspNetRoles r ON r.Id = ur.RoleId
                        WHERE r.NormalizedName = 'CUSTOMER') AS TotalCustomers,
                    (SELECT COUNT(*) FROM AspNetUserRoles ur
                        INNER JOIN AspNetRoles r ON r.Id = ur.RoleId
                        WHERE r.NormalizedName = 'SERVICEPROVIDER') AS TotalServiceProviders,
                    (SELECT COUNT(*) FROM ProviderServices ps
                        INNER JOIN AspNetUsers u ON u.Id = ps.ProviderUserId
                        INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
                        INNER JOIN AspNetRoles r ON r.Id = ur.RoleId AND r.NormalizedName = 'SERVICEPROVIDER'
                        WHERE ps.IsActive = 1
                          AND (u.LockoutEnd IS NULL OR u.LockoutEnd <= UTC_TIMESTAMP(6))) AS ActiveServices,
                    (SELECT COUNT(*) FROM Bookings) AS TotalBookings,
                    (SELECT COUNT(*) FROM Bookings WHERE Status = 'Pending') AS PendingBookings,
                    (SELECT COUNT(*) FROM Bookings WHERE Status = 'Completed') AS CompletedBookings;
                """;

            var row = await connection.QuerySingleAsync<DashboardStatisticsViewModel>(
                new CommandDefinition(sql, cancellationToken: cancellationToken));
            row.Role = role;
            row.IsAvailable = true;
            return row;
        }

        var column = role == AppRoles.ServiceProvider ? "ProviderUserId" : "CustomerUserId";
        var userSql = $"""
            SELECT
                COUNT(*) AS TotalBookings,
                CAST(COALESCE(SUM(CASE WHEN Status = 'Pending' THEN 1 ELSE 0 END), 0) AS SIGNED) AS PendingBookings,
                CAST(COALESCE(SUM(CASE WHEN Status IN ('Pending', 'Assigned') THEN 1 ELSE 0 END), 0) AS SIGNED) AS AwaitingBookings,
                CAST(COALESCE(SUM(CASE WHEN Status = 'InProgress' THEN 1 ELSE 0 END), 0) AS SIGNED) AS InProgressBookings,
                CAST(COALESCE(SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END), 0) AS SIGNED) AS CompletedBookings,
                CAST(COALESCE(SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END), 0) AS SIGNED) AS CancelledBookings
            FROM Bookings
            WHERE `{column}` = @UserId;
            """;

        var stats = await connection.QuerySingleAsync<DashboardStatisticsViewModel>(
            new CommandDefinition(userSql, new { UserId = userId }, cancellationToken: cancellationToken));
        stats.Role = role;
        stats.IsAvailable = true;
        return stats;
    }

    private async Task<BookingDetailsViewModel?> GetDetailsAsync(
        string whereSql,
        object parameters,
        CancellationToken cancellationToken)
    {
        var sql = $"""
            SELECT {SummaryColumns}, {DetailColumns}
            {SummaryFrom}
            WHERE {whereSql}
            LIMIT 1;
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<BookingDetailsViewModel>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));
    }

    private async Task<BookingListPageViewModel> QueryPageAsync(
        string ownerSql,
        string? ownerId,
        BookingListQuery query,
        CancellationToken cancellationToken)
    {
        var page = QueryText.Page(query.Page);
        var pageSize = QueryText.PageSize(query.PageSize, 10);
        var status = BookingStatuses.IsKnown(query.Status) ? query.Status : null;
        var parameters = new
        {
            OwnerId = ownerId,
            Status = status,
            Search = QueryText.LikeTerm(query.Search),
            Take = pageSize,
            Skip = (page - 1) * pageSize
        };

        var where = $"""
            WHERE {ownerSql}
              AND (@Status IS NULL OR b.Status = @Status)
              AND (
                    @Search IS NULL
                    OR ps.ServiceName LIKE CONCAT('%', @Search, '%') ESCAPE '\\'
                    OR b.City LIKE CONCAT('%', @Search, '%') ESCAPE '\\'
                    OR cu.FullName LIKE CONCAT('%', @Search, '%') ESCAPE '\\'
                  )
            """;

        var countSql = $"SELECT COUNT(*) {SummaryFrom} {where};";
        var pageSql = $"""
            SELECT {SummaryColumns}
            {SummaryFrom}
            {where}
            ORDER BY b.CreatedAtUtc DESC, b.Id DESC
            LIMIT @Take OFFSET @Skip;
            """;

        await using var connection = ConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        var total = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        var bookings = await connection.QueryAsync<BookingSummaryViewModel>(
            new CommandDefinition(pageSql, parameters, cancellationToken: cancellationToken));

        return new BookingListPageViewModel
        {
            Status = status,
            Search = query.Search,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            TotalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize),
            Bookings = bookings.AsList()
        };
    }

    private static (string Sql, string? OwnerId) OwnerFilter(string role, string userId)
    {
        if (role == AppRoles.Customer)
        {
            return ("b.CustomerUserId = @OwnerId", userId);
        }

        if (role == AppRoles.ServiceProvider)
        {
            return ("b.ProviderUserId = @OwnerId", userId);
        }

        return ("1 = 1", null);
    }

    private sealed class ServicePriceRow
    {
        public long Id { get; set; }

        public string ProviderUserId { get; set; } = string.Empty;

        public decimal Price { get; set; }
    }

    private sealed class BookingStatusRow
    {
        public string Status { get; set; } = string.Empty;

        public string CustomerUserId { get; set; } = string.Empty;

        public string ProviderUserId { get; set; } = string.Empty;
    }
}
