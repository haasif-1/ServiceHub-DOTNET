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

doc.save(OUTPUT)
print(OUTPUT)
