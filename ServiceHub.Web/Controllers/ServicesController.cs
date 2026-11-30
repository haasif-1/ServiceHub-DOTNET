using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;
using ServiceHub.Web.Services;

namespace ServiceHub.Web.Controllers;

[AllowAnonymous]
[Route("Services")]
public sealed class ServicesController : Controller
{
    private readonly IServiceRepository _services;
    private readonly ILogger<ServicesController> _logger;

    public ServicesController(IServiceRepository services, ILogger<ServicesController> logger)
    {
        _services = services;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? category, int page = 1, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(category) && !ServiceCategories.Contains(category))
        {
            category = null;
        }

        try
        {
            var model = await _services.SearchServicesAsync(
                new ServiceSearchCriteria
                {
                    Search = search,
                    Category = category,
                    Page = page,
                    PageSize = 9,
                    ActiveOnly = true
                },
                cancellationToken);
            return View(model);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Service catalog could not be loaded.");
            TempData["ErrorMessage"] = "The service catalog is unavailable right now.";
            return View(new ServiceCatalogPageViewModel { Search = search, Category = category, Page = 1 });
        }
    }

    [HttpGet("SearchData")]
    public async Task<IActionResult> SearchData(string? search, string? category, int page = 1, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(category) && !ServiceCategories.Contains(category))
        {
            category = null;
        }

        try
        {
            var model = await _services.SearchServicesAsync(
                new ServiceSearchCriteria
                {
                    Search = search,
                    Category = category,
                    Page = page,
                    PageSize = 9,
                    ActiveOnly = true
                },
                cancellationToken);

            return Ok(new
            {
                success = true,
                model.Page,
                model.PageSize,
                model.TotalCount,
                model.TotalPages,
                services = model.Services.Select(service => new
                {
                    service.Id,
                    service.ServiceName,
                    service.Description,
                    service.Category,
                    service.Price,
                    PriceFormatted = service.Price.ToString("0.00"),
                    service.EstimatedDurationMinutes,
                    service.ProviderName
                })
            });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Service catalog search failed.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                success = false,
                message = "The service catalog is unavailable right now."
            });
        }
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Details(long id, CancellationToken cancellationToken)
    {
        try
        {
            var service = await _services.GetServiceDetailsAsync(id, cancellationToken);
            return service is null ? NotFound() : View(service);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Service {ServiceId} could not be loaded.", id);
            TempData["ErrorMessage"] = "That service could not be loaded.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet("{id:long}/Book")]
    public async Task<IActionResult> Book(long id, CancellationToken cancellationToken)
    {
        try
        {
            var service = await _services.GetServiceDetailsAsync(id, cancellationToken);
            if (service is null)
            {
                return NotFound();
            }

            BookingSessionStore.Save(HttpContext.Session, new BookingDraft { ServiceId = id });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Booking could not be started for service {ServiceId}.", id);
            TempData["ErrorMessage"] = "Booking could not be started. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        if (User.IsInRole(AppRoles.Customer))
        {
            return RedirectToAction("Create", "CustomerBookings");
        }

        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("AccessDenied", "Account");
        }

        return RedirectToAction("Login", "Account");
    }
}
