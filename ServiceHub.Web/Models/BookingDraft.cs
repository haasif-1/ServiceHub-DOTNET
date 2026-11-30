namespace ServiceHub.Web.Models;

/// <summary>
/// Temporary booking progress stored in session.
/// Prices, user ids, and provider ownership are intentionally absent.
/// </summary>
public sealed class BookingDraft
{
    public long ServiceId { get; set; }

    public string? BookingDate { get; set; }

    public string? PreferredTime { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? Notes { get; set; }
}
