using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;
using ServiceHub.Web.Services;

namespace ServiceHub.Web.Controllers;

[Authorize(Roles = AppRoles.Admin, Policy = AuthorizationPolicies.ManageBookings)]
[Route("Admin/Bookings")]
public sealed class AdminBookingsController : Controller
{
    private readonly IBookingRepository _bookings;
    private readonly IProviderRepository _providers;
    private readonly BookingService _bookingService;
    private readonly ILogger<AdminBookingsController> _logger;

    public AdminBookingsController(
        IBookingRepository bookings,
        IProviderRepository providers,
        BookingService bookingService,
        ILogger<AdminBookingsController> logger)
    {
        _bookings = bookings;
        _providers = providers;
        _bookingService = bookingService;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? status, string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _bookings.GetAllBookingsAsync(
                new BookingListQuery { Status = status, Search = search, Page = page },
                cancellationToken);
            return View(model);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Admin booking list failed.");
            TempData["ErrorMessage"] = "Bookings could not be loaded.";
            return View(new BookingListPageViewModel());
        }
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookings.GetBookingByIdAsync(id, cancellationToken);
            if (booking is null)
            {
                return NotFound();
            }

            var providers = await _providers.GetActiveProvidersAsync(cancellationToken);
            return View(new AdminBookingDetailsPageViewModel
            {
                Booking = booking,
                Providers = providers,
                Assignment = new AssignBookingFormViewModel()
            });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Admin booking {BookingId} failed to load.", id);
            TempData["ErrorMessage"] = "That booking could not be loaded.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost("{id:long}/Assign")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthorizationPolicies.AssignProviders)]
    public async Task<IActionResult> Assign(long id, AssignBookingFormViewModel model, CancellationToken cancellationToken)
    {
        var wantsJson = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
            || Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        if (!ModelState.IsValid)
        {
            const string message = "Choose a service provider.";
            if (wantsJson)
            {
                return BadRequest(new { success = false, message });
            }

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var result = await _bookingService.AssignProviderAsync(id, model.ProviderUserId, cancellationToken);
            if (wantsJson)
            {
                return result.Succeeded
                    ? Ok(new { success = true, message = result.Message })
                    : StatusCode(result.StatusCode, new { success = false, message = result.Message });
            }

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Admin assignment failed for booking {BookingId}.", id);
            const string message = "The provider could not be assigned.";
            if (wantsJson)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { success = false, message });
            }

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
