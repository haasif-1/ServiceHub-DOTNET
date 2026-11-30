using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Data.Repositories.Interfaces;

namespace ServiceHub.Web.ViewComponents;

public sealed class ServiceCategoriesViewComponent : ViewComponent
{
    private readonly IServiceRepository _services;
    private readonly ILogger<ServiceCategoriesViewComponent> _logger;

    public ServiceCategoriesViewComponent(
        IServiceRepository services,
        ILogger<ServiceCategoriesViewComponent> logger)
    {
        _services = services;
        _logger = logger;
    }

    public async Task<IViewComponentResult> InvokeAsync(string? selected = null)
    {
        IReadOnlyList<string> categories = [];
        var available = true;
        try
        {
            categories = await _services.GetActiveCategoriesAsync(HttpContext.RequestAborted);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            available = false;
            _logger.LogError(exception, "Service categories could not be loaded.");
        }

        return View(new ServiceCategoryListViewModel
        {
            IsAvailable = available,
            Selected = selected,
            Categories = categories
        });
    }
}

public sealed class ServiceCategoryListViewModel
{
    public bool IsAvailable { get; init; }

    public string? Selected { get; init; }

    public IReadOnlyList<string> Categories { get; init; } = [];
}
