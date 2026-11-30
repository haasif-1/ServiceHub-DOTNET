using System.Net;
using ServiceHub.Web.Data.Repositories;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Tests;

public class BookingAccessTests : IClassFixture<ServiceHubWebApplicationFactory>
{
    private readonly ServiceHubWebApplicationFactory _factory;

    public BookingAccessTests(ServiceHubWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Repository_types_follow_the_generic_and_specialized_contracts()
    {
        Assert.NotNull(typeof(IRepository<ProviderService, long>).GetMethod(nameof(IRepository<ProviderService, long>.AddAsync)));
        Assert.True(typeof(IBookingRepository).IsAssignableFrom(typeof(BookingRepository)));
        Assert.True(typeof(IRepository<Booking, long>).IsAssignableFrom(typeof(BookingRepository)));
        Assert.True(typeof(IServiceRepository).IsAssignableFrom(typeof(ServiceRepository)));
        Assert.True(typeof(IProviderRepository).IsAssignableFrom(typeof(ProviderRepository)));
    }

    [Fact]
    public async Task Anonymous_visitors_can_open_the_service_catalog()
    {
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Services");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Browse services", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Catalog_search_reports_unavailable_storage_when_mysql_is_not_configured()
    {
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Services/SearchData");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Theory]
    [InlineData("/Customer/Bookings")]
    [InlineData("/Customer/Bookings/Create")]
    [InlineData("/ServiceProvider/Bookings")]
    [InlineData("/Admin/Bookings")]
    [InlineData("/Admin/Providers")]
    public async Task Anonymous_visitors_are_sent_to_login_for_protected_booking_pages(string path)
    {
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.OriginalString ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
