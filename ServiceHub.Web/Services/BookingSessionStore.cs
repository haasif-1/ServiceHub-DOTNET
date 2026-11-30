using System.Text.Json;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Services;

/// <summary>
/// Reads and writes the temporary booking draft in ASP.NET Core session.
/// The session cookie only identifies the server-side entry. It is not an authentication token.
/// </summary>
public static class BookingSessionStore
{
    public const string Key = "BookingDraft";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static BookingDraft? Get(ISession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var json = session.GetString(Key);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BookingDraft>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static void Save(ISession session, BookingDraft draft)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(draft);
        session.SetString(Key, JsonSerializer.Serialize(draft, JsonOptions));
    }

    public static void Clear(ISession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.Remove(Key);
    }
}
