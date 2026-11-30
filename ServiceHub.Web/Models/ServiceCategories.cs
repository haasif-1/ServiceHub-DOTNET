namespace ServiceHub.Web.Models;

/// <summary>
/// Controlled list of service categories stored on each offered service.
/// </summary>
public static class ServiceCategories
{
    public const string General = "General";
    public const string Cleaning = "Cleaning";

    public static readonly string[] All =
    [
        Cleaning,
        "Plumbing",
        "Electrical",
        "Carpentry",
        "Painting",
        "Appliance Repair",
        "Gardening",
        "Pest Control",
        "Moving",
        General
    ];

    public static bool Contains(string? category)
    {
        return !string.IsNullOrWhiteSpace(category)
            && All.Contains(category, StringComparer.Ordinal);
    }
}
