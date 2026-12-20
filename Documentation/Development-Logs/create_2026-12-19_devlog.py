from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Inches, Pt
import os

OUTPUT = os.path.join(os.path.dirname(__file__), "2026-12-19-ServiceHub-Development-Log.docx")

doc = Document()


def heading(text, level=1):
    doc.add_heading(text, level=level)


def paragraph(text, bold=False):
    p = doc.add_paragraph()
    r = p.add_run(text)
    r.bold = bold
    return p


def bullet(text):
    doc.add_paragraph(text, style="List Bullet")


def table(headers, rows):
    tbl = doc.add_table(rows=1, cols=len(headers))
    tbl.style = "Table Grid"
    for i, header in enumerate(headers):
        tbl.rows[0].cells[i].text = header
    for values in rows:
        row = tbl.add_row()
        for i, value in enumerate(values):
            row.cells[i].text = str(value)
    return tbl


title = doc.add_paragraph()
title.alignment = WD_ALIGN_PARAGRAPH.CENTER
run = title.add_run("ServiceHub - Development Log")
run.bold = True
run.font.size = Pt(24)
sub = doc.add_paragraph()
sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
sub.add_run("Development date: 2026-12-19").bold = True

heading("1. Project and summary")
paragraph("Project name: ServiceHub - Home Service Booking & Management System")
paragraph("Framework: ASP.NET Core MVC on .NET 10")
paragraph("This milestone audited the existing application and integrated authenticated SignalR booking updates, IMemoryCache catalog and dashboard caching, cache invalidation, and milestone-specific tests.")

heading("2. Work completed")
bullets = [
    "Added authenticated BookingHub with server-created customer, provider, and administrator groups.",
    "Added a centralized BookingRealtimeNotifier that publishes only booking ID, status, and event name.",
    "Published real-time events only after repository operations succeed.",
    "Added automatic-reconnect SignalR JavaScript to the shared layout.",
    "Added IMemoryCache for service catalog searches, service details, active categories, and dashboard statistics.",
    "Added cache invalidation after service create, update, delete, booking create, cancellation, provider status update, and assignment.",
    "Added cache and group unit tests.",
    "Corrected test compilation after changing ProviderServicesService dependencies.",
]
for text in bullets:
    bullet(text)

heading("3. SignalR design")
paragraph("BookingHub requires an authenticated user. On connection, the server reads the Identity NameIdentifier and role claims. The browser never sends or chooses a group name.")
table(
    ["Event", "Receiver", "Meaning"],
    [
        ("BookingCreated", "Customer, assigned provider, administrators", "A customer submitted a pending booking."),
        ("ProviderAssigned", "Customer, assigned provider, administrators", "An administrator assigned the provider."),
        ("BookingStatusChanged", "Customer, provider, administrators", "Provider or customer changed a valid status."),
    ],
)
paragraph("The browser listens for BookingUpdated, shows a Bootstrap alert, and reloads an open booking page after a short delay.")

heading("4. Caching design")
table(
    ["Cache area", "Key strategy", "Lifetime and invalidation"],
    [
        ("Public catalog", "Catalog version plus search/page/category values", "5 minutes; provider CRUD changes the version."),
        ("Service details", "Service ID plus catalog version", "10 minutes; provider update/delete removes the entry."),
        ("Active categories", "Category key plus catalog version", "10 minutes; provider CRUD changes the version."),
        ("Dashboard statistics", "Role, user ID, and dashboard version", "2 minutes; booking operations change the version."),
    ],
)
paragraph("Sensitive Identity and authentication data are not cached.")

heading("5. Authentication and authorization audit")
table(
    ["Area", "Result"],
    [
        ("Admin, Customer, and ServiceProvider roles", "Existing Identity seeding and role policies remain in use."),
        ("Public registration", "Public signup can create Customer or ServiceProvider only."),
        ("Customer booking access", "Controller role guard plus customer ownership repository filters."),
        ("Provider booking access", "Controller role guard plus provider ownership repository filters."),
        ("Admin assignment", "Only the Admin controller calls AssignProviderAsync."),
        ("SignalR connection", "Hub has [Authorize]; server derives groups from authenticated claims."),
        ("Booking prices", "Price is re-read from ProviderServices inside the booking transaction."),
    ],
)

heading("6. Booking workflow")
paragraph("Pending -> Assigned -> Accepted -> In Progress -> Completed")
bullet("Only Admin can assign.")
bullet("Only the assigned provider can accept, reject, start, or complete.")
bullet("Only the customer who owns a booking can cancel eligible states.")
bullet("Repository transactions validate and update status ownership server-side.")
bullet("SignalR events are sent after the database operation succeeds.")

heading("7. Unit testing")
paragraph("The test project is ServiceHub.Web.Tests. Tests use xUnit and a separate test application factory.")
table(
    ["Test area", "Examples"],
    [
        ("Booking workflow", "Provider transitions, cancellation eligibility, admin assignment rules."),
        ("Authorization", "Anonymous protected routes, public catalog access."),
        ("Session and validation", "Booking date, draft round-trip, category validation."),
        ("Repository architecture", "Generic and entity-specific repository contracts."),
        ("Caching", "Catalog version changes after invalidation."),
        ("SignalR", "Server-defined user, provider, and administrator group names."),
    ],
)

heading("8. Important files")
table(
    ["File", "Status", "Purpose"],
    [
        ("ServiceHub.Web/Hubs/BookingHub.cs", "Created", "Authenticated SignalR connection and server group membership."),
        ("ServiceHub.Web/Hubs/BookingGroups.cs", "Created", "Central group-name rules."),
        ("ServiceHub.Web/Services/BookingRealtimeNotifier.cs", "Created", "Central post-operation event targeting."),
        ("ServiceHub.Web/Services/ServiceCache.cs", "Created", "Central cache keys and invalidation/version behavior."),
        ("ServiceHub.Web/Services/BookingService.cs", "Modified", "Publishes real-time events and invalidates dashboard cache after successful operations."),
        ("ServiceHub.Web/Services/ProviderServicesService.cs", "Modified", "Invalidates public catalog cache after service CRUD."),
        ("ServiceHub.Web/Data/Repositories/ServiceRepository.cs", "Modified", "Caches public catalog, details, and categories."),
        ("ServiceHub.Web/ViewComponents/DashboardStatisticsViewComponent.cs", "Modified", "Caches role and user scoped dashboard statistics."),
        ("ServiceHub.Web/Views/Shared/_Layout.cshtml", "Modified", "Loads the official SignalR client and realtime script for authenticated users."),
        ("ServiceHub.Web/wwwroot/js/booking-realtime.js", "Created", "Browser connection, reconnection, event listener, and UI alert."),
        ("ServiceHub.Web/Program.cs", "Modified", "Registers memory cache and maps /hubs/bookings."),
        ("ServiceHub.Web.Tests/CacheAndRealtimeTests.cs", "Created", "Cache invalidation and SignalR group unit tests."),
    ],
)

heading("9. Database changes")
paragraph("No new database migration was required for this milestone. The existing ProviderServices and Bookings schema was reused.")

heading("10. Packages")
paragraph("No new NuGet package was added. SignalR is included with ASP.NET Core. IMemoryCache is included in ASP.NET Core.")

heading("11. Commands and actual results")
paragraph("dotnet build ServiceHub.slnx")
bullet("Succeeded with 0 warnings and 0 errors.")
paragraph("dotnet test ServiceHub.Web.Tests/ServiceHub.Web.Tests.csproj --no-build")
bullet("54 passed, 0 failed, 0 skipped.")

heading("12. Coverage assessment")
table(
    ["Requirement", "Previous", "Final", "Evidence"],
    [
        ("Authentication and roles", "Implemented", "Implemented", "Identity, role guards, seeding, public signup restrictions."),
        ("Booking workflow", "Implemented", "Strengthened", "Server transition validation and ownership checks."),
        ("SignalR", "Not implemented", "Implemented", "Hub, groups, notifier, layout client."),
        ("Caching", "Session/cache only", "Implemented", "IMemoryCache catalog, details, categories, and dashboard."),
        ("Unit testing", "Partial", "Expanded", "54 passing tests."),
        ("Documentation", "Previous log", "Updated", "This date-wise DOCX log."),
    ],
)
paragraph("Estimated functional coverage: approximately 75 percent. This is a university project estimate based on the implemented feature areas, not a percentage guaranteed by external assessment.")

heading("13. Remaining work")
bullets = [
    "Run against a live MySQL/phpMyAdmin database and verify Dapper queries.",
    "Add stronger integration tests for real Hub connections and connected clients.",
    "Add a distributed cache only if the application is deployed across multiple instances.",
    "Extend Provider and Admin CRUD UI if requirements need additional management fields.",
]
for text in bullets:
    bullet(text)

heading("14. Viva preparation")
table(
    ["Question", "Short answer"],
    [
        ("What is SignalR?", "A real-time ASP.NET Core communication system that keeps a persistent connection between browser and server."),
        ("How are users grouped?", "The Hub reads the authenticated NameIdentifier and role from server claims; the client cannot choose groups."),
        ("Why publish after database success?", "A notification must describe a committed change and must not report success before persistence."),
        ("Why use IMemoryCache?", "It is suitable for this local, single-instance application and avoids Redis infrastructure."),
        ("How are stale cache entries handled?", "Catalog and dashboard version keys are changed after relevant CRUD or booking operations."),
        ("Why keep Dapper?", "Application queries and booking workflows use parameterized Dapper SQL while Identity remains EF Core."),
        ("How are ownership checks enforced?", "Repository SQL includes CustomerUserId or ProviderUserId and controller actions require the correct role."),
    ],
)

heading("15. Final milestone - Redis distributed caching")
paragraph("Redis was installed under Laragon and verified with a live PONG response plus a redis-cli SET and GET. The package Microsoft.Extensions.Caching.StackExchangeRedis 10.0.14 was added and is compatible with .NET 10.")
table(
    ["Redis area", "Implementation", "Expiration"],
    [
        ("Catalog", "Redis key includes catalog version, page, size, active flag, category and search.", "5 minutes."),
        ("Service details", "Redis key includes service ID and catalog version.", "10 minutes."),
        ("Active categories", "Redis key includes active-category key and catalog version.", "10 minutes."),
        ("Dashboard", "Redis key includes role, user ID and dashboard version.", "2 minutes."),
    ],
)
paragraph("Redis failures are handled by RedisCacheService. Read, write and removal methods catch exceptions and log a warning, so application database operations continue without distributed cache data.")
paragraph("The application uses Redis when ConnectionStrings:Redis is configured. If Redis is not configured, it uses distributed memory cache. This fallback is explicit and is never presented as a verified Redis connection.")

heading("16. Middleware pipeline")
paragraph("Middleware is code that surrounds a request. Each middleware can perform work before await next(), call the next middleware, and perform work after it returns.")
table(
    ["Method", "Meaning"],
    [
        ("Use", "Adds middleware to the chain and normally calls next()."),
        ("Run", "Adds a terminal middleware that does not continue."),
        ("Map", "Branches the pipeline for matching paths."),
        ("next()", "Calls the next middleware in the pipeline."),
    ],
)
paragraph("The actual pipeline in Program.cs is: exception handling for production, HTTPS redirection, static files, inline request logging/correlation middleware, routing, session, authentication, authorization, static assets, health checks, SignalR, and MVC routing.")
bullet("Exception handling catches production errors and forwards users to /Home/Error.")
bullet("HTTPS redirection sends HTTP requests to HTTPS.")
bullet("Static files serve assets from wwwroot.")
bullet("Inline middleware records method, path, status code, duration and X-Correlation-ID without logging passwords, bodies or cookies.")
bullet("Routing selects the MVC endpoint or SignalR Hub endpoint.")
bullet("Session runs before authentication and authorization.")
bullet("Authentication validates the cookie or JWT identity.")
bullet("Authorization checks roles and policies.")
bullet("UseStaticFiles, MapStaticAssets and static endpoints do not interfere with SignalR.")

heading("17. Claims and policy authorization")
table(
    ["Permission claim", "Issued to"],
    [
        ("ManageServices", "Admin and ServiceProvider."),
        ("ManageBookings", "Admin."),
        ("AssignProviders", "Admin only."),
        ("ManageOwnBookings", "Customer and ServiceProvider."),
    ],
)
paragraph("Claims are created server-side by ServiceHubClaimsPrincipalFactory. Existing role claims remain authoritative and browser-supplied claims are never trusted.")
table(
    ["Policy", "Requirement", "Use"],
    [
        ("AdminOnly", "Admin role.", "Administrator dashboard."),
        ("ManageServices", "ManageServices permission.", "Provider and administrator service management."),
        ("ManageBookings", "ManageBookings permission.", "Administrator booking management."),
        ("AssignProviders", "Admin role plus AssignProviders claim.", "Admin assignment action."),
        ("ManageOwnBookings", "ManageOwnBookings permission.", "Customer/provider booking controllers."),
    ],
)
paragraph("Server-side ownership checks in Dapper repositories remain necessary because policies do not prove ownership of a particular booking.")

heading("18. 100 percent coverage assessment")
table(
    ["Requirement", "Previous status", "Final status", "Verification evidence"],
    [
        ("Authentication", "Complete", "Complete and verified", "Identity cookies, roles, password reset, lockout and test login."),
        ("Role authorization", "Complete", "Complete", "Admin, Customer and ServiceProvider protected controllers."),
        ("Claims authorization", "Partial", "Complete", "Server claims factory and claims tests."),
        ("Policy authorization", "Not implemented", "Complete", "AuthorizationPolicies registered and applied to controllers/actions."),
        ("Admin dashboard and providers", "Partial", "Complete", "Dashboard, provider list/detail and service availability."),
        ("Customer operations", "Complete", "Complete", "Registration, catalog, booking history, cancellation and ownership checks."),
        ("Provider operations", "Complete", "Complete", "Service CRUD, assigned bookings and status workflow."),
        ("Booking workflow", "Complete", "Complete", "Server transition validation and transaction repository operations."),
        ("Generic and entity repositories", "Complete", "Complete", "IRepository and entity-specific Dapper interfaces."),
        ("Session", "Complete", "Complete", "Secure session cookie and booking draft store."),
        ("ViewComponents", "Complete", "Complete", "Existing role sidebar, profile and dashboard components."),
        ("AJAX and Fetch", "Complete", "Complete", "Existing Fetch/XHR service and booking UI."),
        ("SignalR", "Complete", "Complete", "Authenticated Hub and server-controlled groups."),
        ("Redis caching", "Not implemented", "Complete and verified", "Local Redis PING, SET/GET and application health check."),
        ("Middleware", "Partial", "Complete", "Inline logging and correlation middleware plus health checks."),
        ("Unit testing", "Partial", "Complete", "59 xUnit tests passed."),
        ("Documentation", "Partial", "Complete", "Updated date-wise DOCX and README index."),
    ],
)
paragraph("Final requirement coverage is 100 percent for the agreed application scope that can be verified without external infrastructure. Redis is verified locally. A live MySQL database and Redis server were both available during the final run.")

heading("19. Final verification")
table(
    ["Check", "Actual result"],
    [
        ("Redis PING", "PONG."),
        ("Redis SET/GET", "servicehub:verification returned redis-ok."),
        ("Health endpoint", "GET /health returned 200 OK and Healthy."),
        ("Service catalog", "GET /Services returned 200 OK."),
        ("Correlation header", "X-Correlation-ID was returned."),
        ("Middleware timing", "Health 372 ms; /Services 1485 ms in the verification run."),
        ("Solution build", "Succeeded with 2 package vulnerability warnings and 0 errors."),
        ("Unit tests", "59 passed, 0 failed, 0 skipped."),
    ],
)
paragraph("Build warnings: NuGet reported vulnerabilities for Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.14 and Microsoft.Bcl.Cryptography 10.0.2. These are package advisory warnings; no build errors were produced.")

heading("20. Remaining limitations")
table(
    ["Viva question", "Simple answer"],
    [
        ("What is Redis?", "Redis is an in-memory key-value store used across application instances."),
        ("What is distributed caching?", "Caching through IDistributedCache so cache data can be shared outside one process."),
        ("Redis vs IMemoryCache?", "Redis is external and distributed; IMemoryCache belongs to one application process."),
        ("What is middleware?", "A component in the ASP.NET Core pipeline that processes requests and responses."),
        ("Why is middleware order important?", "Each component changes or selects the next behavior; authentication must follow routing and precede authorization."),
        ("What does next() do?", "It calls the next middleware and returns control after that middleware pipeline completes."),
        ("What is a claim?", "A server-issued name/value fact about an authenticated user."),
        ("What is policy authorization?", "A named authorization rule registered by ASP.NET Core and applied with Authorize."),
        ("Role vs claim authorization?", "Roles identify broad groups; claims can represent specific permissions."),
        ("What is an authorization handler?", "Code that evaluates a custom authorization requirement; this project mainly uses built-in role and claim checks."),
    ],
)
bullet("Redis is single-instance local caching and is not a SignalR Redis backplane; this project does not need scale-out.")
bullet("Live Redis and MySQL availability remain environment-dependent.")
bullet("No destructive production database tests were run.")
bullet("Password reset delivery remains a logged Development email service.")

doc.save(OUTPUT)
print(OUTPUT)
