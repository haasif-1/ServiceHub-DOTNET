namespace ServiceHub.Web.Hubs;

public static class BookingGroups
{
    public const string Administrators = "booking-admin";

    public static string User(string userId) => $"booking-user-{userId}";

    public static string Provider(string providerUserId) => $"booking-provider-{providerUserId}";
}
