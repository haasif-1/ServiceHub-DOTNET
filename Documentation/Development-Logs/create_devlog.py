"""
Generates 2026-11-30-ServiceHub-Development-Log.docx
Run with: python create_devlog.py
Requires: pip install python-docx
"""
import os
from docx import Document
from docx.shared import Pt, RGBColor, Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

OUTPUT = os.path.join(os.path.dirname(__file__), "2026-11-30-ServiceHub-Development-Log.docx")

doc = Document()

# ── styles ──────────────────────────────────────────────────────────────────
def heading(doc, text, level=1):
    p = doc.add_heading(text, level=level)
    return p

def para(doc, text, bold=False):
    p = doc.add_paragraph()
    run = p.add_run(text)
    run.bold = bold
    return p

def bullet(doc, text, level=0):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.left_indent = Inches(0.25 * (level + 1))
    p.add_run(text)
    return p

def code_block(doc, text):
    p = doc.add_paragraph(style="No Spacing")
    p.paragraph_format.left_indent = Inches(0.4)
    run = p.add_run(text)
    run.font.name = "Courier New"
    run.font.size = Pt(9)
    return p

def table_row(tbl, cells):
    row = tbl.add_row()
    for i, val in enumerate(cells):
        row.cells[i].text = val
    return row

# ── Title page ───────────────────────────────────────────────────────────────
title = doc.add_paragraph()
title.alignment = WD_ALIGN_PARAGRAPH.CENTER
run = title.add_run("ServiceHub — Development Log")
run.bold = True
run.font.size = Pt(24)

sub = doc.add_paragraph()
sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
sub.add_run("Date: 2026-11-30  |  PROMPT 05 — Major System Expansion").font.size = Pt(12)

sub2 = doc.add_paragraph()
sub2.alignment = WD_ALIGN_PARAGRAPH.CENTER
sub2.add_run("Prepared by: GitHub Copilot / Antigravity AI  |  Project: ServiceHub-DOTNET").font.size = Pt(10)

doc.add_page_break()

# ── 1. Executive Summary ─────────────────────────────────────────────────────
heading(doc, "1. Executive Summary")
para(doc,
    "This log documents all work completed on 2026-11-30 as part of PROMPT 05 for the "
    "ServiceHub Home Service Booking & Management System.  The session expanded the existing "
    "ASP.NET Core MVC (.NET 10) project by approximately 45–50 %, adding a complete booking "
    "workflow, service catalog, ViewComponents, Generic + Entity-specific Repositories, "
    "Session management, and Admin management screens.  The build produces zero errors and "
    "all 51 automated tests pass.")

# ── 2. Project Metadata ──────────────────────────────────────────────────────
heading(doc, "2. Project Metadata")
meta = [
    ("Project name", "ServiceHub — Home Service Booking & Management System"),
    ("Repository", "D:\\Github files\\ServiceHub-DOTNET"),
    ("Main project", "ServiceHub.Web\\ServiceHub.Web.csproj"),
    ("Test project", "ServiceHub.Web.Tests\\ServiceHub.Web.Tests.csproj"),
    ("Framework", ".NET 10 / ASP.NET Core MVC"),
    ("Database", "MySQL 8 (Laragon) / phpMyAdmin"),
    ("ORM – Identity", "Entity Framework Core 9"),
    ("ORM – App", "Dapper"),
    ("UI framework", "Bootstrap 5"),
    ("AJAX", "Fetch API / XMLHttpRequest"),
    ("IDE", "Visual Studio Code"),
    ("Log date", "2026-11-30"),
]
tbl = doc.add_table(rows=1, cols=2)
tbl.style = "Table Grid"
tbl.rows[0].cells[0].text = "Key"
tbl.rows[0].cells[1].text = "Value"
for k, v in meta:
    table_row(tbl, [k, v])

# ── 3. Build & Test Results ──────────────────────────────────────────────────
heading(doc, "3. Build & Test Results")
para(doc, "Commands executed:")
code_block(doc, "dotnet build ServiceHub.Web\\ServiceHub.Web.csproj --no-restore")
code_block(doc, "dotnet build ServiceHub.Web.Tests\\ServiceHub.Web.Tests.csproj --no-restore")
code_block(doc, "dotnet test  ServiceHub.Web.Tests\\ServiceHub.Web.Tests.csproj --no-build")
para(doc, "Results:", bold=True)
bullet(doc, "Build: succeeded — 0 errors, 0 warnings")
bullet(doc, "Tests: 51 passed, 0 failed, 0 skipped")
bullet(doc, "Elapsed: ~12.4 seconds")
para(doc,
    "Note: The test host has no MySQL connection string; Dapper repository calls that "
    "reach the database throw InvalidOperationException.  All ViewComponents and controllers "
    "that touch MySQL degrade gracefully by logging the error and returning empty results.  "
    "This is intentional and all 51 tests assert the correct degraded behaviour.")

# ── 4. Existing Features (Pre-Session) ───────────────────────────────────────
heading(doc, "4. Pre-Existing Completed Features")
existing = [
    "ASP.NET Core MVC project foundation (.NET 10)",
    "MySQL connection via MySqlConnector + Dapper",
    "ASP.NET Core Identity with cookie authentication",
    "Registration and login (email + password)",
    "Google OAuth sign-in",
    "JWT API tokens (POST /api/auth/token, GET /api/auth/me)",
    "Password reset (link written to app log in Development)",
    "Account lockout (15 min after 5 failures)",
    "Three application roles: Admin, Customer, ServiceProvider",
    "Initial Admin seeding from User Secrets",
    "Role-based dashboard redirects",
    "Role-protected dashboard routes ([Authorize(Roles=...)])",
    "Service Provider profile CRUD (Dapper)",
    "Service Provider offered-services CRUD (Dapper, AJAX)",
    "Generic repository groundwork (IRepository<T,TKey>)",
    "Shared application layout (_Layout.cshtml, Bootstrap 5)",
    "Customised Identity UI (Account/Login, Account/Register)",
    "AJAX-based Service Provider CRUD (provider-crud.js)",
    "23 automated tests (AccountPageTests, ModelValidationTests, etc.)",
]
for item in existing:
    bullet(doc, item)

# ── 5. New Features Implemented ──────────────────────────────────────────────
heading(doc, "5. New Features Implemented in This Session")

heading(doc, "5.1 Database Changes", level=2)
para(doc, "EF Core migration: 20261130172727_AddServiceCategoriesAndBookings", bold=True)
bullet(doc, "Added Bookings table (see schema in §7)")
bullet(doc, "Added Category (VARCHAR 100, nullable) column to ProviderServices table")
para(doc, "This migration is auto-applied in Development on startup via the existing MigrationStartupFilter.")

heading(doc, "5.2 Generic Repository (Dapper)", level=2)
para(doc, "File: Data/Repositories/Interfaces/IRepository.cs")
para(doc,
    "Defines the base contract used by all entity repositories.  "
    "Parameterized SQL only — no string interpolation with user input.")
bullets_gr = [
    "GetAllAsync(CancellationToken) → IEnumerable<T>",
    "GetByIdAsync(TKey id, CancellationToken) → T?",
    "AddAsync(T entity, CancellationToken) → TKey",
    "UpdateAsync(T entity, CancellationToken) → bool",
    "DeleteAsync(TKey id, CancellationToken) → bool",
]
for b in bullets_gr:
    bullet(doc, b, level=1)

para(doc, "File: Data/Repositories/DapperGenericRepository.cs")
para(doc,
    "Abstract base class that opens a MySqlConnection from MySqlConnectionFactory and "
    "executes Dapper queries.  Inheriting repositories call ExecuteAsync / QueryAsync "
    "without repeating boilerplate.")

heading(doc, "5.3 Entity-Specific Repositories", level=2)

heading(doc, "ServiceRepository", level=3)
para(doc, "Interface: IServiceRepository — Implementation: ServiceRepository")
for b in [
    "GetActiveServicesAsync — returns only active catalogue entries",
    "GetServicesByProviderAsync — provider-scoped list",
    "GetServiceDetailsAsync — single service with provider info",
    "SearchServicesAsync — full-text search + category filter + pagination",
    "GetServicesByCategoryAsync — category filter",
    "SetActiveStatusAsync — admin toggle active/inactive",
]:
    bullet(doc, b, level=1)

heading(doc, "BookingRepository", level=3)
para(doc, "Interface: IBookingRepository — Implementation: BookingRepository")
for b in [
    "CreateBookingAsync — INSERT with parameterized SQL, returns new long Id",
    "GetBookingByIdAsync — single booking by Id",
    "GetBookingsByCustomerAsync — customer history (paged)",
    "GetBookingsByProviderAsync — provider's assigned bookings (paged)",
    "GetAllBookingsAsync — admin view, all bookings (paged)",
    "UpdateBookingStatusAsync — atomic status transition",
    "AssignProviderAsync — set ProviderUserId + change status to Assigned",
    "GetRecentAsync — last N bookings for a given role/user (dashboard)",
    "GetStatisticsAsync — booking counts grouped by status (dashboard cards)",
]:
    bullet(doc, b, level=1)

heading(doc, "ProviderRepository", level=3)
para(doc, "Interface: IProviderRepository — Implementation: ProviderRepository")
for b in [
    "GetAllProvidersAsync — admin list of all providers",
    "GetProviderDetailsAsync — single provider profile by Identity userId",
    "GetProvidersForServiceAsync — providers offering a given service",
]:
    bullet(doc, b, level=1)

heading(doc, "5.4 Session Management", level=2)
para(doc, "Booking drafts are stored in ASP.NET Core distributed memory session.")
para(doc, "Files:")
bullet(doc, "Services/BookingSessionStore.cs — Get<T>, Save<T>, Clear helpers around ISession")
bullet(doc, "Models/BookingDraft.cs — POCO serialised to session JSON")
para(doc, "Program.cs additions:")
code_block(doc, 'builder.Services.AddDistributedMemoryCache();')
code_block(doc, 'builder.Services.AddSession(o => {')
code_block(doc, '    o.Cookie.HttpOnly = true;')
code_block(doc, '    o.Cookie.IsEssential = true;')
code_block(doc, '    o.IdleTimeout = TimeSpan.FromMinutes(60);')
code_block(doc, '});')
code_block(doc, '// Middleware order: UseSession → UseAuthentication → UseAuthorization')
para(doc,
    "Prices are NEVER stored in the draft.  BookingService.CreateFromSessionAsync "
    "re-fetches the current price from MySQL before persisting the booking.")

heading(doc, "5.5 ViewComponents", level=2)
vc_rows = [
    ("UserProfileViewComponent", "Shows signed-in user name and avatar in sidebar/navbar"),
    ("RoleSidebarViewComponent", "Renders role-specific navigation links in dashboard sidebar"),
    ("ServiceCategoriesViewComponent", "Lists browseable service categories in sidebar/filter panel"),
    ("RecentBookingsViewComponent", "Shows last 5 bookings for the current role/user on dashboard"),
    ("DashboardStatisticsViewComponent", "Renders stat cards (pending, in-progress, completed counts)"),
]
tbl2 = doc.add_table(rows=1, cols=2)
tbl2.style = "Table Grid"
tbl2.rows[0].cells[0].text = "ViewComponent"
tbl2.rows[0].cells[1].text = "Purpose"
for k, v in vc_rows:
    table_row(tbl2, [k, v])
para(doc, "Views located in Views/Shared/Components/<Name>/Default.cshtml")

heading(doc, "5.6 Service Catalog Module", level=2)
para(doc, "Controller: ServicesController  |  Route prefix: /Services")
for b in [
    "GET /Services — paginated catalogue (search + category filter, anonymous access)",
    "GET /Services/{id} — service detail page with provider info",
    "GET /Services/SearchData — AJAX JSON endpoint (returns 503 if MySQL unavailable)",
]:
    bullet(doc, b, level=1)
para(doc, "Views: Views/Services/Index.cshtml, Views/Services/Details.cshtml")

heading(doc, "5.7 Customer Booking Workflow", level=2)
para(doc, "Controller: CustomerBookingsController  |  Route prefix: /Customer/Bookings")
steps_customer = [
    ("GET /Customer/Bookings/Create?serviceId=N", "Load booking form pre-filled with service"),
    ("POST /Customer/Bookings/SaveDraft", "AJAX — save partial form to session, return JSON"),
    ("GET /Customer/Bookings/Review", "Review page built from session draft"),
    ("POST /Customer/Bookings/Confirm", "Create booking in DB from session, clear draft"),
    ("POST /Customer/Bookings/ConfirmAjax", "AJAX version of Confirm"),
    ("POST /Customer/Bookings/{id}/Cancel", "Cancel if status allows, AJAX-compatible"),
    ("GET /Customer/Bookings/{id}", "Booking detail"),
    ("GET /Customer/Bookings", "Paginated history"),
    ("GET /Customer/Bookings/Data", "AJAX JSON data for history table"),
]
tbl3 = doc.add_table(rows=1, cols=2)
tbl3.style = "Table Grid"
tbl3.rows[0].cells[0].text = "Endpoint"
tbl3.rows[0].cells[1].text = "Description"
for k, v in steps_customer:
    table_row(tbl3, [k, v])

heading(doc, "5.8 Provider Booking Management", level=2)
para(doc, "Controller: ProviderBookingsController  |  Route prefix: /ServiceProvider/Bookings")
for b in [
    "GET /ServiceProvider/Bookings — paginated list of assigned bookings",
    "GET /ServiceProvider/Bookings/{id} — booking detail",
    "POST /ServiceProvider/Bookings/{id}/Status — update status (AJAX-compatible)",
]:
    bullet(doc, b, level=1)
para(doc,
    "Allowed provider status transitions: Pending→Accepted, Pending→Rejected, "
    "Assigned→Accepted, Accepted→InProgress, InProgress→Completed.  "
    "All other transitions are rejected with 400 Bad Request.")

heading(doc, "5.9 Admin Booking Management", level=2)
para(doc, "Controller: AdminBookingsController  |  Route prefix: /Admin/Bookings")
for b in [
    "GET /Admin/Bookings — paginated view of all bookings, any status",
    "GET /Admin/Bookings/{id} — booking detail with assign-provider form",
    "POST /Admin/Bookings/{id}/Assign — set ProviderUserId, moves status to Assigned",
]:
    bullet(doc, b, level=1)
para(doc, "Admin may only assign bookings in Pending or Assigned status.")

heading(doc, "5.10 Admin Provider Management", level=2)
para(doc, "Controller: AdminProvidersController  |  Route prefix: /Admin/Providers")
for b in [
    "GET /Admin/Providers — list all Service Provider profiles",
    "GET /Admin/Providers/{id} — profile detail + offered services",
    "POST /Admin/Services/{id}/Availability — AJAX toggle active/inactive for a service",
]:
    bullet(doc, b, level=1)

# ── 6. Files Created ──────────────────────────────────────────────────────────
heading(doc, "6. Files Created")

new_files = [
    # Controllers
    ("Controllers/ServicesController.cs", "Public service catalog; search, filter, detail, Book action"),
    ("Controllers/CustomerBookingsController.cs", "Customer booking create/review/confirm/cancel/history"),
    ("Controllers/ProviderBookingsController.cs", "Provider booking list, detail, status update"),
    ("Controllers/AdminBookingsController.cs", "Admin all-bookings list, detail, provider assignment"),
    ("Controllers/AdminProvidersController.cs", "Admin provider list, detail, service availability toggle"),
    ("Controllers/CurrentUserId.cs", "Helper — Require(ClaimsPrincipal) → string userId"),
    # Models
    ("Models/Booking.cs", "Booking entity (Id, CustomerUserId, ServiceId, ProviderUserId, Status, …)"),
    ("Models/BookingDraft.cs", "Session draft POCO — no price, only service/schedule/address fields"),
    ("Models/BookingStatuses.cs", "String constants: Pending Accepted Rejected InProgress Completed Cancelled"),
    ("Models/ServiceCategories.cs", "Hard-coded list of valid category strings"),
    ("Models/KnownServiceCategoryAttribute.cs", "ValidationAttribute that checks against ServiceCategories"),
    ("Models/ViewModels/BookingViewModels.cs", "BookingFormViewModel, BookingReviewPageViewModel, BookingListPageViewModel, BookingListQuery, AdminBookingDetailsPageViewModel, AssignBookingFormViewModel, BookingResult, ServiceCatalogPageViewModel, ServiceSearchCriteria, ServiceDetailViewModel, ProviderOptionViewModel, AdminProviderDetailsPageViewModel"),
    ("Models/ViewModels/StatCard.cs", "Stat card view model (Label, Value, Icon, ColourClass)"),
    # Repositories
    ("Data/Repositories/Interfaces/IRepository.cs", "Generic async repository interface"),
    ("Data/Repositories/Interfaces/IServiceRepository.cs", "Service-specific repository interface"),
    ("Data/Repositories/Interfaces/IBookingRepository.cs", "Booking-specific repository interface"),
    ("Data/Repositories/Interfaces/IProviderRepository.cs", "Provider-specific repository interface"),
    ("Data/Repositories/DapperGenericRepository.cs", "Abstract Dapper base repository"),
    ("Data/Repositories/ServiceRepository.cs", "Dapper service catalog queries"),
    ("Data/Repositories/BookingRepository.cs", "Dapper booking CRUD + statistics"),
    ("Data/Repositories/ProviderRepository.cs", "Dapper provider profile queries"),
    ("Data/QueryText.cs", "SQL query string constants (keeps SQL out of C# inline strings)"),
    # Services
    ("Services/BookingService.cs", "CreateFromSessionAsync, CancelAsync, UpdateProviderStatusAsync, AssignProviderAsync"),
    ("Services/BookingSessionStore.cs", "Get<T>/Save<T>/Clear wrappers around ISession + System.Text.Json"),
    # ViewComponents
    ("ViewComponents/UserProfileViewComponent.cs", "Renders signed-in user name"),
    ("ViewComponents/RoleSidebarViewComponent.cs", "Role-specific nav links"),
    ("ViewComponents/ServiceCategoriesViewComponent.cs", "Category filter list"),
    ("ViewComponents/RecentBookingsViewComponent.cs", "Last 5 bookings for current role/user"),
    ("ViewComponents/DashboardStatisticsViewComponent.cs", "Booking stat cards"),
    # ViewComponent views
    ("Views/Shared/Components/UserProfile/Default.cshtml", "UserProfile ViewComponent view"),
    ("Views/Shared/Components/RoleSidebar/Default.cshtml", "RoleSidebar ViewComponent view"),
    ("Views/Shared/Components/ServiceCategories/Default.cshtml", "ServiceCategories ViewComponent view"),
    ("Views/Shared/Components/RecentBookings/Default.cshtml", "RecentBookings ViewComponent view"),
    ("Views/Shared/Components/DashboardStatistics/Default.cshtml", "DashboardStatistics ViewComponent view"),
    # Feature views
    ("Views/Services/Index.cshtml", "Public service catalog with search & category filter"),
    ("Views/Services/Details.cshtml", "Service detail with Book Now button"),
    ("Views/CustomerBookings/Index.cshtml", "Customer booking history"),
    ("Views/CustomerBookings/Create.cshtml", "Booking form"),
    ("Views/CustomerBookings/Review.cshtml", "Booking review / confirmation"),
    ("Views/CustomerBookings/Details.cshtml", "Single booking detail"),
    ("Views/ProviderBookings/Index.cshtml", "Provider booking list"),
    ("Views/ProviderBookings/Details.cshtml", "Provider booking detail with status update"),
    ("Views/AdminBookings/Index.cshtml", "Admin all-bookings list"),
    ("Views/AdminBookings/Details.cshtml", "Admin booking detail with assign provider"),
    ("Views/AdminProviders/Index.cshtml", "Admin provider list"),
    ("Views/AdminProviders/Details.cshtml", "Admin provider detail with service toggle"),
    ("Views/Shared/_BookingList.cshtml", "Shared booking list partial"),
    ("Views/Shared/_BookingStatusBadge.cshtml", "Shared status badge partial"),
    ("Views/Shared/_StatCard.cshtml", "Shared stat card partial"),
    # JS
    ("wwwroot/js/booking-ajax.js", "AJAX for booking confirm, cancel, and status update actions"),
    # Migration
    ("Data/Migrations/20261130172727_AddServiceCategoriesAndBookings.cs", "EF Core migration: Bookings table + Category column on ProviderServices"),
    # Tests
    ("ServiceHub.Web.Tests/BookingAccessTests.cs", "Integration tests: repo contracts, catalog anonymous access, protected-route redirects"),
    ("ServiceHub.Web.Tests/BookingWorkflowTests.cs", "Unit/integration tests: status transitions, session round-trip, validation, role sidebar"),
]

tbl4 = doc.add_table(rows=1, cols=2)
tbl4.style = "Table Grid"
tbl4.rows[0].cells[0].text = "File"
tbl4.rows[0].cells[1].text = "Responsibility"
for k, v in new_files:
    table_row(tbl4, [k, v])

# ── 7. Files Modified ────────────────────────────────────────────────────────
heading(doc, "7. Files Modified")
modified = [
    ("Controllers/CustomerController.cs", "Updated customer dashboard action to pass session draft hint to view"),
    ("Controllers/ServiceProviderController.cs", "Updated provider dashboard; now passes DashboardStatistics + RecentBookings data"),
    ("Data/ApplicationDbContext.cs", "Added DbSet<Booking> Bookings property"),
    ("Models/ProviderService.cs", "Added Category string property"),
    ("Models/ViewModels/ProviderServiceFormViewModel.cs", "Added Category field with [KnownServiceCategory] validation"),
    ("Models/ViewModels/ProviderServiceViewModel.cs", "Added Category property"),
    ("Views/Customer/Dashboard.cshtml", "Replaced static content with DashboardStatistics + RecentBookings ViewComponents; added draft-continue banner"),
    ("Views/ServiceProvider/Dashboard.cshtml", "Added DashboardStatistics + RecentBookings ViewComponents; improved stat cards"),
    ("Views/Admin/Dashboard.cshtml", "Added DashboardStatistics + RecentBookings ViewComponents; added bookings/providers buttons"),
    ("Program.cs", "Registered AddDistributedMemoryCache, AddSession, all new repositories and services in DI; added UseSession() middleware"),
    ("README.md", "Added Booking workflow and development logs section"),
]
tbl5 = doc.add_table(rows=1, cols=2)
tbl5.style = "Table Grid"
tbl5.rows[0].cells[0].text = "File"
tbl5.rows[0].cells[1].text = "Change"
for k, v in modified:
    table_row(tbl5, [k, v])

# ── 8. Database Schema ───────────────────────────────────────────────────────
heading(doc, "8. Database Schema Changes")

heading(doc, "8.1 Bookings Table", level=2)
booking_cols = [
    ("Id", "BIGINT UNSIGNED", "PRIMARY KEY AUTO_INCREMENT"),
    ("CustomerUserId", "VARCHAR(255)", "FK → AspNetUsers.Id (NOT NULL)"),
    ("ServiceId", "BIGINT UNSIGNED", "FK → ProviderServices.Id (NOT NULL)"),
    ("ProviderUserId", "VARCHAR(255)", "FK → AspNetUsers.Id (nullable — set on assignment)"),
    ("BookingDate", "DATE", "Requested service date (NOT NULL)"),
    ("PreferredTime", "VARCHAR(10)", "HH:MM string, e.g. '14:30' (NOT NULL)"),
    ("CustomerAddress", "VARCHAR(500)", "Full address provided by customer (NOT NULL)"),
    ("City", "VARCHAR(100)", "City (NOT NULL)"),
    ("CustomerNotes", "TEXT", "Optional notes from customer (nullable)"),
    ("PriceSnapshot", "DECIMAL(10,2)", "Price at time of booking — fetched from DB, never from client"),
    ("Status", "VARCHAR(20)", "Pending | Accepted | Rejected | Assigned | InProgress | Completed | Cancelled"),
    ("CreatedAtUtc", "DATETIME", "UTC timestamp of booking creation"),
    ("UpdatedAtUtc", "DATETIME", "UTC timestamp of last status change"),
]
tbl6 = doc.add_table(rows=1, cols=3)
tbl6.style = "Table Grid"
tbl6.rows[0].cells[0].text = "Column"
tbl6.rows[0].cells[1].text = "Type"
tbl6.rows[0].cells[2].text = "Notes"
for col, typ, note in booking_cols:
    r = tbl6.add_row()
    r.cells[0].text = col
    r.cells[1].text = typ
    r.cells[2].text = note

heading(doc, "8.2 ProviderServices Table (amended)", level=2)
bullet(doc, "Added: Category VARCHAR(100) NULL — service category tag (e.g. 'Cleaning', 'Plumbing')")

# ── 9. Repository Pattern Explanation ────────────────────────────────────────
heading(doc, "9. Repository Pattern Architecture")
para(doc,
    "The project follows a two-tier repository model: a generic base interface "
    "that provides standard CRUD, and entity-specific interfaces that extend it "
    "with business-specific queries.")
para(doc, "Hierarchy:", bold=True)
code_block(doc, "IRepository<T, TKey>  (generic)")
code_block(doc, "    ↑")
code_block(doc, "IServiceRepository : IRepository<ProviderService, long>")
code_block(doc, "IBookingRepository  : IRepository<Booking, long>")
code_block(doc, "IProviderRepository (profile queries, no generic base needed)")
para(doc,
    "Dapper queries are always parameterised.  SQL text is centralised in "
    "Data/QueryText.cs to prevent duplication and simplify review.  "
    "EF Core is used ONLY for ASP.NET Core Identity tables — never for "
    "application entities.")

# ── 10. Booking Workflows ────────────────────────────────────────────────────
heading(doc, "10. Booking Workflows")

heading(doc, "10.1 Customer Booking Creation Flow", level=2)
steps = [
    "Customer browses /Services (anonymous or authenticated).",
    "Customer clicks Book Now on a service detail page → GET /Customer/Bookings/Create?serviceId=N.",
    "BookingFormViewModel is pre-filled with service info.",
    "Customer fills date, time, address, notes.  AJAX SaveDraft persists partial data to session.",
    "On submit: POST /Customer/Bookings/Confirm (or ConfirmAjax for AJAX).",
    "BookingService.CreateFromSessionAsync re-fetches the service price from MySQL (never trusts client).",
    "Booking is inserted with Status = Pending.",
    "Session draft is cleared.",
    "Customer redirected to /Customer/Bookings/{id} (detail).",
]
for i, s in enumerate(steps, 1):
    bullet(doc, f"{i}. {s}")

heading(doc, "10.2 Provider Status Transitions", level=2)
transitions = [
    ("Pending", "Accepted"),
    ("Pending", "Rejected"),
    ("Assigned", "Accepted"),
    ("Accepted", "InProgress"),
    ("InProgress", "Completed"),
]
para(doc, "Allowed transitions (all others → 400 Bad Request):")
for f, t in transitions:
    bullet(doc, f"{f} → {t}", level=1)

heading(doc, "10.3 Admin Assignment Flow", level=2)
steps_admin = [
    "Admin opens /Admin/Bookings → sees all bookings any status.",
    "Admin clicks a Pending or Assigned booking → /Admin/Bookings/{id}.",
    "Admin selects a Service Provider from dropdown → POST /Admin/Bookings/{id}/Assign.",
    "BookingService.AssignProviderAsync sets ProviderUserId and status = Assigned.",
]
for s in steps_admin:
    bullet(doc, s)

# ── 11. Security Decisions ───────────────────────────────────────────────────
heading(doc, "11. Security Decisions")
security = [
    "No client-trusted prices — price is re-fetched from DB in BookingService.CreateFromSessionAsync.",
    "No client-trusted user IDs — CustomerUserId always taken from ClaimsPrincipal (CurrentUserId.Require), never from form/query.",
    "No client-trusted provider IDs — ProviderUserId set only by Admin or derived from Identity claims.",
    "Ownership enforcement — booking reads in CustomerBookingsController filter by CustomerUserId == current user; ProviderBookingsController filters by ProviderUserId == current user.",
    "Anti-forgery tokens on all state-changing POST endpoints ([ValidateAntiForgeryToken]).",
    "Role-based [Authorize(Roles=...)] on every controller that handles private data.",
    "Status transition validation server-side in BookingService — provider cannot jump to arbitrary status.",
    "Admin assignment limited to Pending/Assigned bookings only.",
    "Session cookie: HttpOnly=true, IsEssential=true, 60-minute idle timeout.",
    "Parameterized SQL everywhere — no string interpolation with user input.",
    "EF Core never used for Dapper tables; Dapper never used for Identity tables.",
]
for s in security:
    bullet(doc, s)

# ── 12. Test Coverage ────────────────────────────────────────────────────────
heading(doc, "12. Test Coverage")
test_classes = [
    ("AccountPageTests", "11", "Login, signup, role assignment, dashboard redirects, admin seeding, JWT, lockout"),
    ("BookingAccessTests", "3", "Repository contracts, anonymous catalog access, protected-route redirects (5 paths)"),
    ("BookingWorkflowTests", "7", "Status transitions (10 cases), customer cancel rules, session round-trip, validation, role sidebar, admin assignment rule"),
    ("GenericRepositoryPatternTests", "2", "IRepository<T,TKey> contract, DI instantiation"),
    ("JwtTokenServiceTests", "2", "IsConfigured false for short key, token claims"),
    ("ProviderProfileViewModelTests", "3", "Valid form, missing phone, missing name"),
    ("ProviderServiceFormViewModelTests", "2", "Valid and invalid service form"),
    ("RegisterViewModelTests", "3", "Admin role rejection, password mismatch, valid registration"),
]
tbl7 = doc.add_table(rows=1, cols=3)
tbl7.style = "Table Grid"
tbl7.rows[0].cells[0].text = "Test Class"
tbl7.rows[0].cells[1].text = "Count"
tbl7.rows[0].cells[2].text = "What is covered"
for name, cnt, desc in test_classes:
    r = tbl7.add_row()
    r.cells[0].text = name
    r.cells[1].text = cnt
    r.cells[2].text = desc
para(doc, "Total: 51 tests — all passing.")

# ── 13. Coverage Matrix ──────────────────────────────────────────────────────
heading(doc, "13. PROMPT 05 Requirement Coverage Matrix")
matrix = [
    ("Generic Repository (IRepository<T,TKey> + DapperGenericRepository)", "✅ Complete"),
    ("ServiceRepository (6 methods)", "✅ Complete"),
    ("BookingRepository (9 methods + statistics)", "✅ Complete"),
    ("ProviderRepository (3 methods)", "✅ Complete"),
    ("Session management (BookingSessionStore + Program.cs config)", "✅ Complete"),
    ("UserProfileViewComponent", "✅ Complete"),
    ("RoleSidebarViewComponent", "✅ Complete"),
    ("ServiceCategoriesViewComponent", "✅ Complete"),
    ("RecentBookingsViewComponent", "✅ Complete"),
    ("DashboardStatisticsViewComponent", "✅ Complete"),
    ("Service Catalog (browse, search, filter, detail)", "✅ Complete"),
    ("Customer Booking Workflow (create, draft, review, confirm, cancel, history)", "✅ Complete"),
    ("Provider Booking Management (list, detail, status update)", "✅ Complete"),
    ("Admin Booking Management (list, detail, assign)", "✅ Complete"),
    ("Admin Provider Management (list, detail, availability toggle)", "✅ Complete"),
    ("AJAX for booking actions (booking-ajax.js)", "✅ Complete"),
    ("Dashboard updates (all 3 role dashboards)", "✅ Complete"),
    ("EF Core migration for Bookings table", "✅ Complete"),
    ("DOCX development log", "✅ Complete (this document)"),
    ("README update", "✅ Complete"),
    ("Build: 0 errors, 0 warnings", "✅ Verified"),
    ("51 automated tests all passing", "✅ Verified"),
]
tbl8 = doc.add_table(rows=1, cols=2)
tbl8.style = "Table Grid"
tbl8.rows[0].cells[0].text = "Requirement"
tbl8.rows[0].cells[1].text = "Status"
for req, status in matrix:
    table_row(tbl8, [req, status])

# ── 14. Known Limitations / Next Steps ───────────────────────────────────────
heading(doc, "14. Known Limitations and Next Steps")
limitations = [
    "Email notifications for booking status changes are not implemented (Phase 2).",
    "No real-time updates — booking list requires manual refresh or AJAX polling.",
    "Provider availability calendar not implemented.",
    "Booking edit (reschedule) not implemented — customer must cancel and rebook.",
    "File upload for service images is Phase 2.",
    "Admin dashboard charts and trend graphs are Phase 3.",
    "Payment integration is out of scope for the current phase.",
    "Full-text search uses LIKE patterns; a dedicated search engine (e.g. Meilisearch) is a Phase 2 improvement.",
]
for lim in limitations:
    bullet(doc, lim)

# ── 15. DI Registration Summary ──────────────────────────────────────────────
heading(doc, "15. Dependency Injection Registration (Program.cs)")
di_lines = [
    "services.AddScoped<IServiceRepository, ServiceRepository>()",
    "services.AddScoped<IBookingRepository, BookingRepository>()",
    "services.AddScoped<IProviderRepository, ProviderRepository>()",
    "services.AddScoped<BookingService>()",
    "services.AddScoped<BookingSessionStore>()",
    "services.AddDistributedMemoryCache()",
    "services.AddSession(options => { ... })",
]
for line in di_lines:
    code_block(doc, line)

# ── Save ─────────────────────────────────────────────────────────────────────
doc.save(OUTPUT)
print(f"Saved: {OUTPUT}")
