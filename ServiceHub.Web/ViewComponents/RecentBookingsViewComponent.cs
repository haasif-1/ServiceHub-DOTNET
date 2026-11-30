using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.ViewComponents;

public sealed class RecentBookingsViewComponent : ViewComponent
{
    private readonly IBookingRepository _bookings;
    private readonly ILogger<RecentBookingsViewComponent> _logger;

    public RecentBookingsViewComponent(
        IBookingRepository bookings,
        ILogger<RecentBookingsViewComponent> logger)
    {
        _bookings = bookings;
        _logger = logger;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = new RecentBookingsComponentViewModel();
        if (User.Identity?.IsAuthenticated != true)
        {
            return View(model);
        }

        var userId = ((ClaimsPrincipal)User).FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return View(model);
        }

        try
        {
            model.IsAvailable = true;
            model.Bookings = await _bookings.GetRecentAsync(
                UserProfileViewComponent.CurrentRole((ClaimsPrincipal)User),
                userId,
                5,
                HttpContext.RequestAborted);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            model.IsAvailable = false;
            _logger.LogError(exception, "Recent bookings could not be loaded.");
        }

        return View(model);
    }
}

public sealed class RecentBookingsComponentViewModel
{
    public bool IsAvailable { get; set; }

    public IReadOnlyList<BookingSummaryViewModel> Bookings { get; set; } = [];
}
