namespace ServiceHub.Web.Models;

public sealed class Booking
{
    public long Id { get; set; }

    public string CustomerUserId { get; set; } = string.Empty;

    public ApplicationUser Customer { get; set; } = null!;

    public long ServiceId { get; set; }

    public ProviderService Service { get; set; } = null!;

    public string ProviderUserId { get; set; } = string.Empty;

    public ApplicationUser Provider { get; set; } = null!;

    public DateTime BookingDate { get; set; }

    public TimeSpan PreferredTime { get; set; }

    public string CustomerAddress { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string? CustomerNotes { get; set; }

    public decimal PriceSnapshot { get; set; }

    public string Status { get; set; } = BookingStatuses.Pending;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
