using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using ServiceHub.Web.Data;
using ServiceHub.Web.Data.Repositories;
using ServiceHub.Web.Data.Repositories.Interfaces;
using ServiceHub.Web.Extensions;
using ServiceHub.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "ServiceHub:";
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}
builder.Services.AddScoped<RedisCacheService>();
builder.Services.AddSignalR();
builder.Services.AddHealthChecks();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = ".ServiceHub.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddServiceHubIdentity(builder.Configuration);
builder.Services.AddSingleton<IMySqlConnectionFactory, MySqlConnectionFactory>();
builder.Services.AddScoped<IProviderServiceRepository, ProviderServiceRepository>();
builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IProviderRepository, ProviderRepository>();
builder.Services.AddScoped<ProviderServicesService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<BookingRealtimeNotifier>();
builder.Services.AddScoped<ServiceCache>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Inline middleware demonstration: middleware is a chain around the request.
// Use calls the next middleware with await next(), then receives the response
// as execution returns. Logging and headers must not read passwords or bodies.
app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();
    var correlationId = context.TraceIdentifier;
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>()
        .CreateLogger("ServiceHub.Middleware.RequestLogging");

    logger.LogInformation(
        "Request {Method} {Path} started with correlation {CorrelationId}",
        context.Request.Method,
        context.Request.Path,
        correlationId);

    await next();
    stopwatch.Stop();

    logger.LogInformation(
        "Request {Method} {Path} finished with status {StatusCode} in {ElapsedMilliseconds} ms",
        context.Request.Method,
        context.Request.Path,
        context.Response.StatusCode,
        stopwatch.ElapsedMilliseconds);
});

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHub<ServiceHub.Web.Hubs.BookingHub>("/hubs/bookings");
app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue("ApplyMigrationsOnStartup", false))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

}

await IdentityDataSeeder.SeedRolesAndAdminAsync(app.Services, app.Configuration);

app.Run();

public partial class Program;
