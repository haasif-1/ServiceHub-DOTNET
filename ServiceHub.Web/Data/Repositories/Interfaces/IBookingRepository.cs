using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Data.Repositories.Interfaces;

public interface IBookingRepository : IRepository<Booking, long>
{
    Task<BookingCreateOutcome> CreateBookingAsync(
        NewBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<BookingDetailsViewModel?> GetBookingByIdAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<BookingOwnership?> GetOwnershipAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<BookingListPageViewModel> GetCustomerBookingsAsync(
        string customerUserId,
        BookingListQuery query,
        CancellationToken cancellationToken = default);

    Task<BookingListPageViewModel> GetProviderBookingsAsync(
        string providerUserId,
        BookingListQuery query,
        CancellationToken cancellationToken = default);

    Task<BookingListPageViewModel> GetAllBookingsAsync(
        BookingListQuery query,
        CancellationToken cancellationToken = default);

    Task<BookingDetailsViewModel?> GetCustomerBookingAsync(
        long id,
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task<BookingDetailsViewModel?> GetProviderBookingAsync(
        long id,
        string providerUserId,
        CancellationToken cancellationToken = default);

    Task<StatusUpdateOutcome> UpdateProviderStatusAsync(
        long id,
        string providerUserId,
        string newStatus,
        CancellationToken cancellationToken = default);

    Task<StatusUpdateOutcome> CancelForCustomerAsync(
        long id,
        string customerUserId,
        CancellationToken cancellationToken = default);

    Task<bool> AssignProviderAsync(
        long id,
        string providerUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingSummaryViewModel>> GetRecentAsync(
        string role,
        string userId,
        int take,
        CancellationToken cancellationToken = default);

    Task<DashboardStatisticsViewModel> GetStatisticsAsync(
        string role,
        string userId,
        CancellationToken cancellationToken = default);
}

public sealed class BookingOwnership
{
    public string CustomerUserId { get; init; } = string.Empty;

    public string ProviderUserId { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;
}

public sealed class NewBookingRequest
{
    public string CustomerUserId { get; init; } = string.Empty;

    public long ServiceId { get; init; }

    public DateTime BookingDate { get; init; }

    public TimeSpan PreferredTime { get; init; }

    public string CustomerAddress { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string? CustomerNotes { get; init; }
}

public sealed class BookingListQuery
{
    public string? Status { get; init; }

    public string? Search { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}

public sealed class BookingCreateOutcome
{
    public long BookingId { get; init; }

    public string? ErrorCode { get; init; }

    public string CustomerUserId { get; init; } = string.Empty;

    public string ProviderUserId { get; init; } = string.Empty;

    public bool Succeeded => ErrorCode is null && BookingId > 0;

    public static BookingCreateOutcome Success(long id, string customerUserId, string providerUserId) =>
        new() { BookingId = id, CustomerUserId = customerUserId, ProviderUserId = providerUserId };

    public static BookingCreateOutcome Fail(string errorCode) => new() { ErrorCode = errorCode };
}

public sealed class StatusUpdateOutcome
{
    public bool Succeeded { get; init; }

    public string Code { get; init; } = string.Empty;

    public string CustomerUserId { get; init; } = string.Empty;

    public string ProviderUserId { get; init; } = string.Empty;

    public static StatusUpdateOutcome Success(string customerUserId, string providerUserId) =>
        new() { Succeeded = true, Code = "ok", CustomerUserId = customerUserId, ProviderUserId = providerUserId };

    public static StatusUpdateOutcome Fail(string code) => new() { Succeeded = false, Code = code };
}
