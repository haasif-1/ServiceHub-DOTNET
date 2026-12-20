using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;
using ServiceHub.Web.Services;

namespace ServiceHub.Web.Controllers;

[Authorize(Roles = AppRoles.Customer, Policy = AuthorizationPolicies.ManageOwnBookings)]
[Route("Customer/Bookings")]
public sealed class CustomerBookingsController : Controller
{
    private readonly IBookingRepository _bookings;
    private readonly IServiceRepository _services;
    private readonly BookingService _bookingService;
    private readonly ILogger<CustomerBookingsController> _logger;

    public CustomerBookingsController(
        IBookingRepository bookings,
        IServiceRepository services,
        BookingService bookingService,
        ILogger<CustomerBookingsController> logger)
    {
        _bookings = bookings;
        _services = services;
        _bookingService = bookingService;
        _logger = logger;
    }

    [HttpGet("")]
    public Task<IActionResult> Index(string? status, string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        return RunPageAsync(async () =>
        {
            var model = await _bookings.GetCustomerBookingsAsync(
                CurrentUserId.Require(User),
                new BookingListQuery { Status = status, Search = search, Page = page },
                cancellationToken);
            return View(model);
        });
    }

    [HttpGet("Data")]
    public async Task<IActionResult> Data(string? status, string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        try
        {
            var model = await _bookings.GetCustomerBookingsAsync(
                CurrentUserId.Require(User),
                new BookingListQuery { Status = status, Search = search, Page = page },
                cancellationToken);
            return Ok(new { success = true, bookings = model.Bookings, model.TotalCount, model.Page });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Customer booking list could not be loaded.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                success = false,
                message = "Your bookings could not be loaded."
            });
        }
    }

    [HttpGet("{id:long}")]
    public Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        return RunPageAsync(async () =>
        {
            var booking = await _bookings.GetCustomerBookingAsync(id, CurrentUserId.Require(User), cancellationToken);
            return booking is null ? NotFound() : View(booking);
        });
    }

    [HttpGet("Create")]
    public Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        return RunPageAsync(async () =>
        {
            var draft = BookingSessionStore.Get(HttpContext.Session);
            if (draft is null || draft.ServiceId <= 0)
            {
                TempData["ErrorMessage"] = "Choose a service before booking.";
                return RedirectToAction("Index", "Services");
            }

            var service = await _services.GetServiceDetailsAsync(draft.ServiceId, cancellationToken);
            if (service is null)
            {
                BookingSessionStore.Clear(HttpContext.Session);
                TempData["ErrorMessage"] = "That service is no longer available.";
                return RedirectToAction("Index", "Services");
            }

            ViewData["Service"] = service;
            return View(BookingService.ToForm(draft));
        });
    }

    [HttpPost("Draft")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDraft(BookingFormViewModel model, CancellationToken cancellationToken)
    {
        var draft = BookingSessionStore.Get(HttpContext.Session);
        if (draft is null || draft.ServiceId <= 0 || model.ServiceId != draft.ServiceId)
        {
            TempData["ErrorMessage"] = "Your booking draft has expired. Start again from the service page.";
            return RedirectToAction("Index", "Services");
        }

        model.ServiceId = draft.ServiceId;
        if (!ModelState.IsValid)
        {
            try
            {
                ViewData["Service"] = await _services.GetServiceDetailsAsync(draft.ServiceId, cancellationToken);
            }
            catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
            {
                _logger.LogError(exception, "Service details could not be reloaded for the booking draft.");
            }

            return View("Create", model);
        }

        BookingSessionStore.Save(HttpContext.Session, BookingService.ToDraft(model));
        return RedirectToAction(nameof(Review));
    }

    [HttpGet("Review")]
    public Task<IActionResult> Review(CancellationToken cancellationToken)
    {
        return RunPageAsync(async () =>
        {
            var draft = BookingSessionStore.Get(HttpContext.Session);
            if (draft is null || draft.ServiceId <= 0 || string.IsNullOrWhiteSpace(draft.Address))
            {
                TempData["ErrorMessage"] = "Complete the booking form before reviewing it.";
                return RedirectToAction(nameof(Create));
            }

            var service = await _services.GetServiceDetailsAsync(draft.ServiceId, cancellationToken);
            if (service is null)
            {
                BookingSessionStore.Clear(HttpContext.Session);
                TempData["ErrorMessage"] = "That service is no longer available.";
                return RedirectToAction("Index", "Services");
            }

            return View(new BookingReviewPageViewModel
            {
                Service = service,
                Form = BookingService.ToForm(draft)
            });
        });
    }

    [HttpPost("Confirm")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Confirm(CancellationToken cancellationToken)
    {
        return ConfirmCoreAsync(WantsJson(), cancellationToken);
    }

    [HttpPost("ConfirmAjax")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ConfirmAjax(CancellationToken cancellationToken)
    {
        return ConfirmCoreAsync(wantsJson: true, cancellationToken);
    }

    [HttpPost("{id:long}/Cancel")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(long id, CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(id, WantsJson(), cancellationToken);
    }

    [HttpPost("{id:long}/CancelAjax")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CancelAjax(long id, CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(id, wantsJson: true, cancellationToken);
    }

    private async Task<IActionResult> ConfirmCoreAsync(bool wantsJson, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _bookingService.CreateFromSessionAsync(
                CurrentUserId.Require(User),
                HttpContext.Session,
                cancellationToken);

            if (wantsJson)
            {
                return ToJson(result);
            }

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Review));
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id = result.BookingId });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Booking confirmation failed.");
            const string message = "The booking could not be saved. Please try again.";
            if (wantsJson)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { success = false, message });
            }

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Review));
        }
    }

    private async Task<IActionResult> ChangeStatusAsync(long id, bool wantsJson, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _bookingService.CancelAsync(id, CurrentUserId.Require(User), cancellationToken);
            if (wantsJson)
            {
                return ToJson(result);
            }

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(result.StatusCode == StatusCodes.Status404NotFound ? nameof(Index) : nameof(Details), new { id });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Customer could not cancel booking {BookingId}.", id);
            const string message = "The booking could not be cancelled. Please try again.";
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

    private IActionResult ToJson(BookingResult result)
    {
        if (result.Succeeded)
        {
            return Ok(new { success = true, message = result.Message, id = result.BookingId });
        }

        return StatusCode(result.StatusCode, new { success = false, message = result.Message });
    }

    private async Task<IActionResult> RunPageAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Customer booking page failed.");
            TempData["ErrorMessage"] = "Bookings are unavailable right now.";
            return RedirectToAction("Dashboard", "Customer");
        }
    }
}
