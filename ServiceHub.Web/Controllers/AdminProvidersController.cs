using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Controllers;

[Authorize(Roles = AppRoles.Admin, Policy = AuthorizationPolicies.ManageServices)]
[Route("Admin/Providers")]
public sealed class AdminProvidersController : Controller
{
    private readonly IProviderRepository _providers;
    private readonly IProviderServiceRepository _providerServices;
    private readonly IServiceRepository _services;
    private readonly ILogger<AdminProvidersController> _logger;

    public AdminProvidersController(
        IProviderRepository providers,
        IProviderServiceRepository providerServices,
        IServiceRepository services,
        ILogger<AdminProvidersController> logger)
    {
        _providers = providers;
        _providerServices = providerServices;
        _services = services;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var providers = await _providers.GetAllProvidersAsync(cancellationToken);
            return View(providers);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Admin provider list failed.");
            TempData["ErrorMessage"] = "Service providers could not be loaded.";
            return View(Array.Empty<Models.ViewModels.ProviderOptionViewModel>());
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        try
        {
            var provider = await _providers.GetProviderDetailsAsync(id, cancellationToken);
            if (provider is null)
            {
                return NotFound();
            }

            var services = await _providerServices.GetForProviderAsync(id, cancellationToken);
            return View(new Models.ViewModels.AdminProviderDetailsPageViewModel
            {
                Provider = provider,
                Services = services
            });
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Admin provider details failed for {ProviderId}.", id);
            TempData["ErrorMessage"] = "That provider profile could not be loaded.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost("/Admin/Services/{id:long}/Availability")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvailability(long id, bool isActive, string? providerId, CancellationToken cancellationToken)
    {
        var wantsJson = Request.Headers["X-Requested-With"] == "XMLHttpRequest"
            || Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        try
        {
            var updated = await _services.SetActiveStatusAsync(id, isActive, cancellationToken);
            var message = updated
                ? (isActive ? "The service is active." : "The service is inactive.")
                : "That service was not found.";

            if (wantsJson)
            {
                return updated
                    ? Ok(new { success = true, message, isActive })
                    : NotFound(new { success = false, message });
            }

            TempData[updated ? "SuccessMessage" : "ErrorMessage"] = message;
            if (!string.IsNullOrWhiteSpace(providerId))
            {
                return RedirectToAction(nameof(Details), new { id = providerId });
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Admin could not change availability for service {ServiceId}.", id);
            const string message = "The service status could not be changed.";
            if (wantsJson)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { success = false, message });
            }

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
