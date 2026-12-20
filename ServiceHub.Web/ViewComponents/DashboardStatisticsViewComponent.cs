using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using ServiceHub.Web.Services;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;
using ServiceHub.Web.Models.ViewModels;

namespace ServiceHub.Web.ViewComponents;

public sealed class DashboardStatisticsViewComponent : ViewComponent
{
    private readonly IBookingRepository _bookings;
    private readonly ILogger<DashboardStatisticsViewComponent> _logger;
    private readonly IMemoryCache _cache;
    private readonly RedisCacheService _redisCache;

    public DashboardStatisticsViewComponent(
        IBookingRepository bookings,
        ILogger<DashboardStatisticsViewComponent> logger,
        IMemoryCache cache,
        RedisCacheService redisCache)
    {
        _bookings = bookings;
        _logger = logger;
        _cache = cache;
        _redisCache = redisCache;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var role = UserProfileViewComponent.CurrentRole((ClaimsPrincipal)User);
        var unavailable = new DashboardStatisticsViewModel
        {
            Role = role,
            IsAvailable = false
        };

        var userId = ((ClaimsPrincipal)User).FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId))
        {
            return View(unavailable);
        }

        if (role is not (AppRoles.Admin or AppRoles.Customer or AppRoles.ServiceProvider))
        {
            return View(unavailable);
        }

        try
        {
            var version = await _redisCache.GetVersionAsync(
                "servicehub:redis:dashboard-version",
                HttpContext.RequestAborted);
            var key = $"servicehub:dashboard:{role}:{userId}:{version}";
            var distributedKey = $"servicehub:redis:dashboard:{role}:{userId}:{version}";
            var distributedStats = await _redisCache.GetAsync<DashboardStatisticsViewModel>(
                distributedKey,
                HttpContext.RequestAborted);
            if (distributedStats is not null)
            {
                return View(distributedStats);
            }

            var stats = await _cache.GetOrCreateAsync(key, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                entry.SlidingExpiration = TimeSpan.FromMinutes(1);
                return await _bookings.GetStatisticsAsync(role, userId, HttpContext.RequestAborted);
            });
            await _redisCache.SetAsync(
                distributedKey,
                stats,
                TimeSpan.FromMinutes(2),
                HttpContext.RequestAborted);
            return View(stats);
        }
        catch (Exception exception) when (exception is MySqlException or InvalidOperationException)
        {
            _logger.LogError(exception, "Dashboard statistics could not be loaded for {Role}.", role);
            return View(unavailable);
        }
    }
}
