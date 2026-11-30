using System.ComponentModel.DataAnnotations;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Models.ViewModels;

public sealed class ServiceCatalogItemViewModel
{
    public long Id { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Category { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int EstimatedDurationMinutes { get; set; }

    public bool IsActive { get; set; }

    public string ProviderName { get; set; } = string.Empty;

    public string? ProviderPhone { get; set; }
}

public sealed class ServiceCatalogPageViewModel
{
    public string? Search { get; set; }

    public string? Category { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 9;

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public IReadOnlyList<ServiceCatalogItemViewModel> Services { get; set; } = [];

    public IReadOnlyList<string> Categories { get; set; } = [];
}

public sealed class ServiceSearchCriteria
{
    public string? Search { get; init; }

    public string? Category { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 9;

    public bool ActiveOnly { get; init; } = true;
}

public sealed class BookingFormViewModel : IValidatableObject
{
    public long ServiceId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Preferred date")]
    public DateTime? BookingDate { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Preferred time")]
    public TimeSpan? PreferredTime { get; set; }

    [Required]
    [StringLength(300, MinimumLength = 5)]
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BookingDate is not DateTime date)
        {
            yield break;
        }

        var day = date.Date;
        var today = DateTime.UtcNow.Date;
        if (day < today)
        {
            yield return new ValidationResult(
                "Choose today or a future date.",
                [nameof(BookingDate)]);
        }
        else if (day > today.AddDays(180))
        {
            yield return new ValidationResult(
                "Bookings can be made up to 6 months ahead.",
                [nameof(BookingDate)]);
        }
    }
}

public class BookingSummaryViewModel
{
    public long Id { get; set; }

    public long ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string ProviderName { get; set; } = string.Empty;

    public DateTime BookingDate { get; set; }

    public TimeSpan PreferredTime { get; set; }

    public string City { get; set; } = string.Empty;

    public decimal PriceSnapshot { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public string StatusDisplay => BookingStatuses.DisplayName(Status);
}

public sealed class BookingDetailsViewModel : BookingSummaryViewModel
{
    public string CustomerAddress { get; set; } = string.Empty;

    public string? CustomerNotes { get; set; }

    public string? CustomerPhone { get; set; }

    public string? ProviderPhone { get; set; }

    public string Category { get; set; } = string.Empty;

    public int EstimatedDurationMinutes { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class BookingListPageViewModel
{
    public string? Status { get; set; }

    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public IReadOnlyList<BookingSummaryViewModel> Bookings { get; set; } = [];
}

public sealed class AssignBookingFormViewModel
{
    [Required]
    [Display(Name = "Service provider")]
    public string ProviderUserId { get; set; } = string.Empty;
}

public sealed class AdminBookingDetailsPageViewModel
{
    public BookingDetailsViewModel Booking { get; set; } = new();

    public AssignBookingFormViewModel Assignment { get; set; } = new();

    public IReadOnlyList<ProviderOptionViewModel> Providers { get; set; } = [];
}

public sealed class ProviderOptionViewModel
{
    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int ActiveServiceCount { get; set; }

    public bool IsLockedOut { get; set; }
}

public sealed class ProviderDetailsViewModel
{
    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public int ActiveServiceCount { get; set; }

    public int TotalServiceCount { get; set; }

    public bool IsLockedOut { get; set; }
}

public sealed class AdminProviderDetailsPageViewModel
{
    public ProviderDetailsViewModel Provider { get; set; } = new();

    public IReadOnlyList<ProviderServiceViewModel> Services { get; set; } = [];
}

public sealed class DashboardStatisticsViewModel
{
    public string Role { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }

    public int TotalCustomers { get; set; }

    public int TotalServiceProviders { get; set; }

    public int ActiveServices { get; set; }

    public int TotalBookings { get; set; }

    public int PendingBookings { get; set; }

    public int AwaitingBookings { get; set; }

    public int InProgressBookings { get; set; }

    public int CompletedBookings { get; set; }

    public int CancelledBookings { get; set; }
}

public sealed class UserProfileSummaryViewModel
{
    public string DisplayName { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime? MemberSinceUtc { get; set; }
}

public sealed class RoleSidebarViewModel
{
    public string Role { get; set; } = string.Empty;

    public IReadOnlyList<RoleSidebarLink> Links { get; set; } = [];
}

public sealed class RoleSidebarLink
{
    public string Text { get; set; } = string.Empty;

    public string Controller { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;
}

public sealed class BookingReviewPageViewModel
{
    public ServiceCatalogItemViewModel Service { get; set; } = new();

    public BookingFormViewModel Form { get; set; } = new();
}

public sealed class BookingResult
{
    public bool Succeeded { get; init; }

    public string Message { get; init; } = string.Empty;

    public int StatusCode { get; init; }

    public long? BookingId { get; init; }

    public static BookingResult Success(string message, long? bookingId = null)
    {
        return new BookingResult
        {
            Succeeded = true,
            Message = message,
            StatusCode = StatusCodes.Status200OK,
            BookingId = bookingId
        };
    }

    public static BookingResult Fail(string message, int statusCode = StatusCodes.Status400BadRequest)
    {
        return new BookingResult
        {
            Succeeded = false,
            Message = message,
            StatusCode = statusCode
        };
    }
}
