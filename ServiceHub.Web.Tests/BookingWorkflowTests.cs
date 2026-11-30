using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;
using ServiceHub.Web.Services;
using ServiceHub.Web.ViewComponents;

namespace ServiceHub.Web.Tests;

public class BookingWorkflowTests
{
    [Theory]
    [InlineData(BookingStatuses.Pending, BookingStatuses.Accepted, true)]
    [InlineData(BookingStatuses.Pending, BookingStatuses.Rejected, true)]
    [InlineData(BookingStatuses.Assigned, BookingStatuses.Accepted, true)]
    [InlineData(BookingStatuses.Accepted, BookingStatuses.InProgress, true)]
    [InlineData(BookingStatuses.InProgress, BookingStatuses.Completed, true)]
    [InlineData(BookingStatuses.Pending, BookingStatuses.Completed, false)]
    [InlineData(BookingStatuses.Completed, BookingStatuses.Accepted, false)]
    [InlineData(BookingStatuses.Rejected, BookingStatuses.Accepted, false)]
    [InlineData(BookingStatuses.Cancelled, BookingStatuses.Accepted, false)]
    public void Provider_can_only_make_allowed_status_changes(string current, string next, bool allowed)
    {
        Assert.Equal(allowed, BookingStatuses.CanProviderSet(current, next));
    }

    [Theory]
    [InlineData(BookingStatuses.Pending, true)]
    [InlineData(BookingStatuses.Assigned, true)]
    [InlineData(BookingStatuses.Accepted, true)]
    [InlineData(BookingStatuses.InProgress, false)]
    [InlineData(BookingStatuses.Completed, false)]
    public void Customer_can_cancel_only_before_work_starts(string status, bool allowed)
    {
        Assert.Equal(allowed, BookingStatuses.CanCustomerCancel(status));
    }

    [Fact]
    public void Admin_can_assign_only_pending_or_assigned_bookings()
    {
        Assert.True(BookingStatuses.CanAdminAssign(BookingStatuses.Pending));
        Assert.True(BookingStatuses.CanAdminAssign(BookingStatuses.Assigned));
        Assert.False(BookingStatuses.CanAdminAssign(BookingStatuses.Accepted));
        Assert.False(BookingStatuses.CanAdminAssign(BookingStatuses.Completed));
    }

    [Fact]
    public void Booking_draft_round_trips_without_a_price()
    {
        var form = new BookingFormViewModel
        {
            ServiceId = 12,
            BookingDate = new DateTime(2026, 12, 2),
            PreferredTime = new TimeSpan(9, 30, 0),
            Address = "12 Garden Road",
            City = "Lahore",
            Notes = "Gate code 221"
        };

        var session = new DictionarySession();
        BookingSessionStore.Save(session, BookingService.ToDraft(form));
        var restored = BookingService.ToForm(BookingSessionStore.Get(session)!);

        Assert.Equal(12, restored.ServiceId);
        Assert.Equal(new DateTime(2026, 12, 2), restored.BookingDate);
        Assert.Equal(new TimeSpan(9, 30, 0), restored.PreferredTime);
        Assert.Equal("12 Garden Road", restored.Address);
        Assert.Equal("Lahore", restored.City);
        Assert.Equal("Gate code 221", restored.Notes);
        Assert.DoesNotContain("Price", JsonSerializer.Serialize(BookingSessionStore.Get(session)), StringComparison.OrdinalIgnoreCase);

        BookingSessionStore.Clear(session);
        Assert.Null(BookingSessionStore.Get(session));
    }

    [Fact]
    public void Broken_session_json_is_ignored()
    {
        var session = new DictionarySession();
        session.SetString(BookingSessionStore.Key, "{not json");

        Assert.Null(BookingSessionStore.Get(session));
    }

    [Fact]
    public void Past_booking_date_fails_validation()
    {
        var model = new BookingFormViewModel
        {
            ServiceId = 1,
            BookingDate = DateTime.UtcNow.Date.AddDays(-1),
            PreferredTime = new TimeSpan(10, 0, 0),
            Address = "12 Garden Road",
            City = "Lahore"
        };

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(model.BookingDate)));
    }

    [Fact]
    public void Unknown_service_category_fails_validation()
    {
        var model = new ProviderServiceFormViewModel
        {
            ServiceName = "Home cleaning",
            Category = "Not a real category",
            Price = 20m,
            EstimatedDurationMinutes = 60
        };

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(model.Category)));
    }

    [Fact]
    public void Role_sidebar_lists_customer_booking_links()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Role, AppRoles.Customer)
        ], "test"));

        var model = RoleSidebarViewComponent.Build(user);

        Assert.Equal(AppRoles.Customer, model.Role);
        Assert.Contains(model.Links, link => link.Text == "My bookings" && link.Controller == "CustomerBookings");
        Assert.Contains(model.Links, link => link.Controller == "Services");
    }

    private sealed class DictionarySession : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

        public string Id => "test-session";

        public bool IsAvailable => true;

        public IEnumerable<string> Keys => _values.Keys;

        public void Clear() => _values.Clear();

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Remove(string key) => _values.Remove(key);

        public void Set(string key, byte[] value) => _values[key] = value;

        public bool TryGetValue(string key, out byte[] value)
        {
            if (_values.TryGetValue(key, out var stored))
            {
                value = stored;
                return true;
            }

            value = [];
            return false;
        }
    }
}
