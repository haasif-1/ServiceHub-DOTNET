namespace ServiceHub.Web.Data;

public static class QueryText
{
    public static string? LikeTerm(string? value, int maxLength = 80)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            trimmed = trimmed[..maxLength];
        }

        return trimmed
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }

    public static int Page(int page)
    {
        return page < 1 ? 1 : Math.Min(page, 1000);
    }

    public static int PageSize(int pageSize, int fallback, int max = 50)
    {
        if (pageSize < 1)
        {
            return fallback;
        }

        return Math.Min(pageSize, max);
    }
}
