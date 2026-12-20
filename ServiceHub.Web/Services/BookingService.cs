using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.Services;

/// <summary>
/// Booking rules that must not trust prices, customer ids, or provider ids from the browser.
/// </summary>
public sealed class BookingService
{
    private readonly IBookingRepository _bookings;
    private readonly BookingRealtimeNotifier _notifier;
    private readonly IMemoryCache _cache;
    private readonly RedisCacheService? _redisCache;

    public BookingService(
        IBookingRepository bookings,
        BookingRealtimeNotifier notifier,
        IMemoryCache cache,
        RedisCacheService? redisCache = null)
    {
        _bookings = bookings;
        _notifier = notifier;
        _cache = cache;
        _redisCache = redisCache;
    }

    public static BookingDraft ToDraft(BookingFormViewModel model)
    {
        return new BookingDraft
        {
            ServiceId = model.ServiceId,
            BookingDate = model.BookingDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            PreferredTime = model.PreferredTime?.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
            Address = model.Address?.Trim(),
            City = model.City?.Trim(),
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim()
        };
    }

    public static BookingFormViewModel ToForm(BookingDraft draft)
    {
        DateTime? date = null;
        if (DateTime.TryParseExact(
                draft.BookingDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            date = parsedDate;
        }

        TimeSpan? time = null;
        if (TryParseTime(draft.PreferredTime, out var parsedTime))
        {
            time = parsedTime;
        }

        return new BookingFormViewModel
        {
            ServiceId = draft.ServiceId,
            BookingDate = date,
            PreferredTime = time,
            Address = draft.Address ?? string.Empty,
            City = draft.City ?? string.Empty,
            Notes = draft.Notes
        };
    }

    public async Task<BookingResult> CreateFromSessionAsync(
        string customerUserId,
        ISession session,
        CancellationToken cancellationToken = default)
    {
        var draft = BookingSessionStore.Get(session);
        if (draft is null || draft.ServiceId <= 0)
        {
            return BookingResult.Fail("Your booking draft has expired. Start again from the service page.");
        }

        if (!TryBuildRequest(customerUserId, draft, out var request, out var error))
        {
            return BookingResult.Fail(error);
        }

        var outcome = await _bookings.CreateBookingAsync(request, cancellationToken);
        if (!outcome.Succeeded)
        {
            return outcome.ErrorCode switch
            {
                "duplicate" => BookingResult.Fail(
                    "You already have an open booking for this service at that time.",
                    StatusCodes.Status409Conflict),
                _ => BookingResult.Fail("That service is no longer available to book.")
            };
        }

        BookingSessionStore.Clear(session);
        await _notifier.NotifyAsync(
            outcome.CustomerUserId,
            outcome.ProviderUserId,
            new BookingRealtimeEvent(outcome.BookingId, BookingStatuses.Pending, "BookingCreated"),
            cancellationToken);
        await InvalidateDashboardStatisticsAsync(cancellationToken);
        return BookingResult.Success("Your booking was submitted and is pending.", outcome.BookingId);
    }

    public async Task<BookingResult> CancelAsync(
        long bookingId,
        string customerUserId,
        CancellationToken cancellationToken = default)
    {
        var outcome = await _bookings.CancelForCustomerAsync(bookingId, customerUserId, cancellationToken);
        var result = MapStatusOutcome(outcome, "The booking was cancelled.");
        if (outcome.Succeeded)
        {
            await _notifier.NotifyAsync(
                outcome.CustomerUserId,
                outcome.ProviderUserId,
                new BookingRealtimeEvent(bookingId, BookingStatuses.Cancelled, "BookingStatusChanged"),
                cancellationToken);
            await InvalidateDashboardStatisticsAsync(cancellationToken);
        }
        return result;
    }

    public async Task<BookingResult> UpdateProviderStatusAsync(
        long bookingId,
        string providerUserId,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        var outcome = await _bookings.UpdateProviderStatusAsync(
            bookingId,
            providerUserId,
            newStatus,
            cancellationToken);
        var result = MapStatusOutcome(outcome, "The booking status was updated.");
        if (outcome.Succeeded)
        {
            await _notifier.NotifyAsync(
                outcome.CustomerUserId,
                outcome.ProviderUserId,
                new BookingRealtimeEvent(bookingId, newStatus, "BookingStatusChanged"),
                cancellationToken);
            await InvalidateDashboardStatisticsAsync(cancellationToken);
        }
        return result;
    }


    public async Task<BookingResult> AssignProviderAsync(
        long bookingId,
        string providerUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(providerUserId))
        {
            return BookingResult.Fail("Choose a service provider.");
        }

        var booking = await _bookings.GetBookingByIdAsync(bookingId, cancellationToken);
        if (booking is null)
        {
            return BookingResult.Fail("Booking not found.", StatusCodes.Status404NotFound);
        }

        if (!BookingStatuses.CanAdminAssign(booking.Status))
        {
            return BookingResult.Fail("This booking can no longer be assigned.");
        }

        var assigned = await _bookings.AssignProviderAsync(bookingId, providerUserId, cancellationToken);
        if (!assigned)
        {
            return BookingResult.Fail("Choose an active service provider. The booking may also have changed.");
        }

        var ownership = await _bookings.GetOwnershipAsync(bookingId, cancellationToken);
        if (ownership is not null)
        {
            await _notifier.NotifyAsync(
                ownership.CustomerUserId,
                ownership.ProviderUserId,
                new BookingRealtimeEvent(bookingId, BookingStatuses.Assigned, "ProviderAssigned"),
                cancellationToken);
        }
        await InvalidateDashboardStatisticsAsync(cancellationToken);
        return BookingResult.Success("The booking was assigned.");
    }

    private async Task InvalidateDashboardStatisticsAsync(CancellationToken cancellationToken)
    {
        _cache.Remove("servicehub:dashboard:version");
        if (_redisCache is not null)
        {
            await _redisCache.RemoveAsync("servicehub:redis:dashboard-version", cancellationToken);
        }
    }

    private static BookingResult MapStatusOutcome(StatusUpdateOutcome outcome, string successMessage)
    {
        if (outcome.Succeeded)
        {
            return BookingResult.Success(successMessage);
        }

        return outcome.Code switch
        {
            "not_found" => BookingResult.Fail("Booking not found.", StatusCodes.Status404NotFound),
            "conflict" => BookingResult.Fail(
                "The booking changed before it could be updated. Refresh and try again.",
                StatusCodes.Status409Conflict),
            _ => BookingResult.Fail("That status change is not allowed.")
        };
    }

    private static bool TryBuildRequest(
        string customerUserId,
        BookingDraft draft,
        out NewBookingRequest request,
        out string error)
    {
        request = new NewBookingRequest();
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(customerUserId) || draft.ServiceId <= 0)
        {
            error = "The booking could not be started.";
            return false;
        }

        if (!DateTime.TryParseExact(
                draft.BookingDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            error = "Enter a valid booking date.";
            return false;
        }

        var day = date.Date;
        var today = DateTime.UtcNow.Date;
        if (day < today || day > today.AddDays(180))
        {
            error = "Choose a date from today through the next 6 months.";
            return false;
        }

        if (!TryParseTime(draft.PreferredTime, out var time))
        {
            error = "Enter a valid preferred time.";
            return false;
        }

        var address = draft.Address?.Trim() ?? string.Empty;
        var city = draft.City?.Trim() ?? string.Empty;
        if (address.Length is < 5 or > 300 || city.Length is < 2 or > 80)
        {
            error = "Enter a complete address and city.";
            return false;
        }

        var notes = string.IsNullOrWhiteSpace(draft.Notes) ? null : draft.Notes.Trim();
        if (notes is { Length: > 1000 })
        {
            error = "Notes must be 1000 characters or fewer.";
            return false;
        }

        request = new NewBookingRequest
        {
            CustomerUserId = customerUserId,
            ServiceId = draft.ServiceId,
            BookingDate = day,
            PreferredTime = time,
            CustomerAddress = address,
            City = city,
            CustomerNotes = notes
        };
        return true;
    }

    private static bool TryParseTime(string? value, out TimeSpan time)
    {
        return TimeSpan.TryParseExact(
            value,
            ["hh\\:mm", "hh\\:mm\\:ss"],
            CultureInfo.InvariantCulture,
            out time);
    }
}
