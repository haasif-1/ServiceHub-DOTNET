using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;
using ServiceHub.Web.Services;

namespace ServiceHub.Web.Controllers;

[Authorize(Roles = AppRoles.ServiceProvider, Policy = AuthorizationPolicies.ManageOwnBookings)]
[Route("ServiceProvider/Bookings")]
public sealed class ProviderBookingsController : Controller
{
    private readonly IBookingRepository _bookings;
    private readonly BookingService _bookingService;
    private readonly ILogger<ProviderBookingsController> _logger;

    public ProviderBookingsController(
        IBookingRepository bookings,
        BookingService bookingService,
        ILogger<ProviderBookingsController> logger)
    {
        _bookings = bookings;
        _bookingService = bookingService;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? status, string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _bookings.GetProviderBookingsAsync(
                CurrentUserId.Require(User),
                new BookingListQuery { Status = status, Search = search, Page = page },
                cancellationToken);
            return View(model);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Provider booking list failed.");
            TempData["ErrorMessage"] = "Assigned bookings could not be loaded.";
            return View(new BookingListPageViewModel());
        }
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookings.GetProviderBookingAsync(id, CurrentUserId.Require(User), cancellationToken);
            return booking is null ? NotFound() : View(booking);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Provider booking {BookingId} failed to load.", id);
            TempData["ErrorMessage"] = "That booking could not be loaded.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost("{id:long}/Status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(long id, string status, CancellationToken cancellationToken)
    {
        var wantsJson = WantsJson();
        try
        {
            var result = await _bookingService.UpdateProviderStatusAsync(
                id,
                CurrentUserId.Require(User),
                status,
                cancellationToken);

            if (wantsJson)
            {
                return result.Succeeded
                    ? Ok(new { success = true, message = result.Message, status })
                    : StatusCode(result.StatusCode, new { success = false, message = result.Message });
            }

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Provider status update failed for booking {BookingId}.", id);
            const string message = "The booking could not be updated.";
            if (wantsJson)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { success = false, message });
            }

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private bool WantsJson()
    {
        return Request.Headers["X-Requested-With"] == "XMLHttpRequest"
            || Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }
}
