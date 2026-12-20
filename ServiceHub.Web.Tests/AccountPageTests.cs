using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ServiceHub.Web.Data;
using ServiceHub.Web.Models;

namespace ServiceHub.Web.Tests;

public class AccountPageTests : IClassFixture<ServiceHubWebApplicationFactory>
{
    private readonly ServiceHubWebApplicationFactory _factory;

    public AccountPageTests(ServiceHubWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_page_returns_success()
    {
        using var client = CreateClient();
        var response = await client.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Log in", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Startup_seeds_exactly_the_supported_roles()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var roles = roleManager.Roles
            .Select(role => role.Name ?? string.Empty)
            .ToArray();

        Assert.True(db.Database.IsInMemory());
        Assert.Equal(
            new[] { AppRoles.Admin, AppRoles.Customer, AppRoles.ServiceProvider }.OrderBy(role => role, StringComparer.Ordinal),
            roles.OrderBy(role => role, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Configured_admin_is_seeded_idempotently_and_can_log_in()
    {
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
        var adminPassword = $"{Guid.NewGuid():N}Aa1!";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InitialAdmin:Email"] = adminEmail,
                ["InitialAdmin:Password"] = adminPassword
            })
            .Build();

        await IdentityDataSeeder.SeedRolesAndAdminAsync(_factory.Services, configuration);
        await IdentityDataSeeder.SeedRolesAndAdminAsync(_factory.Services, configuration);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(adminEmail);

        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, AppRoles.Admin));
        Assert.True(await userManager.CheckPasswordAsync(admin, adminPassword));
        Assert.Equal(1, userManager.Users.Count(user => user.Email == adminEmail));

        using var client = CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        using var loginContent = CreateLoginContent(adminEmail, adminPassword, token, "https://example.com");
        var loginResponse = await client.PostAsync("/Account/Login", loginContent);

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal("/Admin/Dashboard", loginResponse.Headers.Location?.OriginalString);

        var dashboardResponse = await client.GetAsync("/Admin/Dashboard");
        Assert.Equal(HttpStatusCode.OK, dashboardResponse.StatusCode);
    }

    [Theory]
    [InlineData("/Dashboard")]
    [InlineData("/Admin/Dashboard")]
    [InlineData("/Customer/Dashboard")]
    [InlineData("/ServiceProvider/Dashboard")]
    public async Task Dashboard_redirects_anonymous_users_to_login(string path)
    {
        using var client = CreateClient();
        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.OriginalString ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Customer", "/Customer/Dashboard", "/Admin/Dashboard", "Customer")]
    [InlineData("ServiceProvider", "/ServiceProvider/Dashboard", "/Customer/Dashboard", "ServiceProvider")]
    public async Task Signup_assigns_requested_role_and_protects_other_dashboards(
        string role,
        string expectedDashboard,
        string forbiddenDashboard,
        string expectedRole)
    {
        using var client = CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Register");
        var email = $"user-{Guid.NewGuid():N}@example.com";
        using var content = new FormUrlEncodedContent(
        [
            new("FullName", "Taylor Service"),
            new("Email", email),
            new("PhoneNumber", "+15555550123"),
            new("Password", "Password1"),
            new("ConfirmPassword", "Password1"),
            new("Role", role),
            new("__RequestVerificationToken", token)
        ]);

        var signupResponse = await client.PostAsync("/Account/Register", content);
        Assert.Equal(HttpStatusCode.Redirect, signupResponse.StatusCode);
        Assert.Equal(expectedDashboard, signupResponse.Headers.Location?.OriginalString);

        var dashboardResponse = await client.GetAsync(expectedDashboard);
        Assert.Equal(HttpStatusCode.OK, dashboardResponse.StatusCode);
        var dashboardHtml = await dashboardResponse.Content.ReadAsStringAsync();
        Assert.Contains("Taylor Service", dashboardHtml);
        Assert.Contains(expectedRole, dashboardHtml);

        var serviceCreationResponse = await client.GetAsync("/ServiceProvider/Services/Create");
        if (role == AppRoles.ServiceProvider)
        {
            Assert.Equal(HttpStatusCode.OK, serviceCreationResponse.StatusCode);
            Assert.Contains("Add a service", await serviceCreationResponse.Content.ReadAsStringAsync());
        }
        else
        {
            Assert.Equal(HttpStatusCode.Redirect, serviceCreationResponse.StatusCode);
            Assert.Equal("/Account/AccessDenied", serviceCreationResponse.Headers.Location?.AbsolutePath);
        }

        var authenticatedLoginResponse = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.Redirect, authenticatedLoginResponse.StatusCode);
        Assert.Equal(expectedDashboard, authenticatedLoginResponse.Headers.Location?.OriginalString);

        var initialLogoutToken = await GetAntiforgeryTokenAsync(client, expectedDashboard);
        using var initialLogoutContent = new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", initialLogoutToken)
        ]);
        var initialLogoutResponse = await client.PostAsync("/Account/Logout", initialLogoutContent);
        Assert.Equal(HttpStatusCode.Redirect, initialLogoutResponse.StatusCode);

        var loginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        using var invalidLoginContent = CreateLoginContent(email, "WrongPassword1", loginToken, "https://example.com");
        var invalidLoginResponse = await client.PostAsync("/Account/Login", invalidLoginContent);
        Assert.Equal(HttpStatusCode.OK, invalidLoginResponse.StatusCode);
        var invalidLoginHtml = await invalidLoginResponse.Content.ReadAsStringAsync();
        Assert.Contains("Invalid email or password.", invalidLoginHtml);

        var validLoginToken = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        using var validLoginContent = CreateLoginContent(email, "Password1", validLoginToken, "https://example.com");
        var loginResponse = await client.PostAsync("/Account/Login", validLoginContent);
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Equal(expectedDashboard, loginResponse.Headers.Location?.OriginalString);

        var forbiddenResponse = await client.GetAsync(forbiddenDashboard);
        Assert.Equal(HttpStatusCode.Redirect, forbiddenResponse.StatusCode);
        Assert.Equal("/Account/AccessDenied", forbiddenResponse.Headers.Location?.AbsolutePath);

        var logoutToken = await GetAntiforgeryTokenAsync(client, expectedDashboard);
        using var logoutContent = new FormUrlEncodedContent(
        [
            new("__RequestVerificationToken", logoutToken)
        ]);
        var logoutResponse = await client.PostAsync("/Account/Logout", logoutContent);
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);

        var anonymousResponse = await client.GetAsync(expectedDashboard);
        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
        Assert.Contains("/Account/Login", anonymousResponse.Headers.Location?.OriginalString ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Public_signup_rejects_admin_role()
    {
        using var client = CreateClient();
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Register");
        using var content = new FormUrlEncodedContent(
        [
            new("FullName", "Unauthorized Admin"),
            new("Email", $"user-{Guid.NewGuid():N}@example.com"),
            new("PhoneNumber", "+15555550123"),
            new("Password", "Password1"),
            new("ConfirmPassword", "Password1"),
            new("Role", "Admin"),
            new("__RequestVerificationToken", token)
        ]);

        var response = await client.PostAsync("/Account/Register", content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Choose Customer or Service Provider.", html);
    }

    [Fact]
    public async Task Jwt_token_endpoint_rejects_unknown_users()
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/token", new
        {
            email = "missing@example.com",
            password = "Password1"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Service_provider_claims_include_service_and_own_booking_permissions()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var claimsFactory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "Test Provider",
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, $"{Guid.NewGuid():N}Aa1!");
        Assert.True(createResult.Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, AppRoles.ServiceProvider)).Succeeded);

        var principal = await claimsFactory.CreateAsync(user);

        Assert.True(principal.HasClaim(AppPermissions.PermissionClaimType, AppPermissions.ManageServices));
        Assert.True(principal.HasClaim(AppPermissions.PermissionClaimType, AppPermissions.ManageOwnBookings));
        Assert.False(principal.HasClaim(AppPermissions.PermissionClaimType, AppPermissions.AssignProviders));
    }

    [Fact]
    public async Task AssignProviders_policy_denies_customer_principals()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var claimsFactory = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var authorizationService = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var email = $"customer-{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "Test Customer",
            CreatedAtUtc = DateTime.UtcNow
        };

        Assert.True((await userManager.CreateAsync(user, $"{Guid.NewGuid():N}Aa1!")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, AppRoles.Customer)).Succeeded);
        var principal = await claimsFactory.CreateAsync(user);
        var result = await authorizationService.AuthorizeAsync(
            principal,
            null,
            AuthorizationPolicies.AssignProviders);

        Assert.False(result.Succeeded);
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
            RegexOptions.CultureInvariant);

        Assert.True(match.Success, "The form did not contain an antiforgery token.");
        return match.Groups[1].Value;
    }

    private static FormUrlEncodedContent CreateLoginContent(
        string email,
        string password,
        string antiforgeryToken,
        string returnUrl)
    {
        return new FormUrlEncodedContent(
        [
            new("Email", email),
            new("Password", password),
            new("RememberMe", "false"),
            new("ReturnUrl", returnUrl),
            new("__RequestVerificationToken", antiforgeryToken)
        ]);
    }
}
