namespace ServiceHub.Web.Models;

/// <summary>
/// Booking status names and the transitions each role is allowed to make.
/// </summary>
public static class BookingStatuses
{
    public const string Pending = "Pending";
    public const string Assigned = "Assigned";
    public const string Accepted = "Accepted";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All =
    [
        Pending,
        Assigned,
        Accepted,
        InProgress,
        Completed,
        Rejected,
        Cancelled
    ];

    public static readonly string[] Open =
    [
        Pending,
        Assigned,
        Accepted,
        InProgress
    ];

    public static bool IsKnown(string? status)
    {
        return status is not null && All.Contains(status, StringComparer.Ordinal);
    }

    public static string DisplayName(string status)
    {
        return status == InProgress ? "In progress" : status;
    }

    public static bool CanProviderSet(string? current, string? next)
    {
        return (current, next) switch
        {
            (Pending, Accepted) => true,
            (Pending, Rejected) => true,
            (Assigned, Accepted) => true,
            (Assigned, Rejected) => true,
            (Accepted, InProgress) => true,
            (InProgress, Completed) => true,
            _ => false
        };
    }

    public static bool CanCustomerCancel(string? current)
    {
        return current is Pending or Assigned or Accepted;
    }

    public static bool CanAdminAssign(string? current)
    {
        return current is Pending or Assigned;
    }
}
