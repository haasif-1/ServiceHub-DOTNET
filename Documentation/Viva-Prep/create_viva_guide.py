"""
Generates ServiceHub-Viva-Code-Flow-Guide.docx
Focused on Code Flow, File Locations, and Viva Q&A (Service Provider -> Admin -> Customer/Catalog -> Cross-Cutting Topics).
"""
import os
from docx import Document
from docx.shared import Pt, RGBColor, Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

OUTPUT = os.path.join(os.path.dirname(__file__), "ServiceHub-Viva-Code-Flow-Guide.docx")

doc = Document()

# Page margins for cleaner reading
for section in doc.sections:
    section.top_margin = Inches(0.75)
    section.bottom_margin = Inches(0.75)
    section.left_margin = Inches(0.75)
    section.right_margin = Inches(0.75)

# Set base font
normal_style = doc.styles["Normal"]
normal_style.font.name = "Calibri"
normal_style.font.size = Pt(10.5)


def set_cell_shading(cell, fill_hex):
    shading = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    cell._tc.get_or_add_tcPr().append(shading)


def set_cell_margins(cell, top=80, bottom=80, left=120, right=120):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement("w:tcMar")
    for m, val in [("top", top), ("bottom", bottom), ("left", left), ("right", right)]:
        node = OxmlElement(f"w:{m}")
        node.set(qn("w:w"), str(val))
        node.set(qn("w:type"), "dxa")
        tcMar.append(node)
    tcPr.append(tcMar)


def h1(text):
    p = doc.add_heading(text, level=1)
    for r in p.runs:
        r.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)
    return p


def h2(text):
    p = doc.add_heading(text, level=2)
    for r in p.runs:
        r.font.color.rgb = RGBColor(0x2B, 0x57, 0x9A)
    return p


def h3(text):
    p = doc.add_heading(text, level=3)
    for r in p.runs:
        r.font.color.rgb = RGBColor(0x33, 0x33, 0x33)
    return p


def p_text(text, bold_prefix=None):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(4)
    if bold_prefix:
        r_pre = p.add_run(bold_prefix)
        r_pre.bold = True
    p.add_run(text)
    return p


def bullet(text, bold_prefix=None, level=0):
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.left_indent = Inches(0.25 * (level + 1))
    p.paragraph_format.space_after = Pt(2)
    if bold_prefix:
        r_pre = p.add_run(bold_prefix)
        r_pre.bold = True
    p.add_run(text)
    return p


def flow_box(lines):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.rows[0].cells[0]
    set_cell_shading(cell, "F2F5F9")
    set_cell_margins(cell, top=100, bottom=100, left=160, right=160)
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(0)
    for idx, line in enumerate(lines):
        if idx > 0:
            p.add_run("\n")
        r = p.add_run(line)
        r.font.name = "Consolas"
        r.font.size = Pt(9)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_table(headers, rows, col_widths=None):
    tbl = doc.add_table(rows=1, cols=len(headers))
    tbl.style = "Table Grid"
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    hdr_cells = tbl.rows[0].cells
    for i, text in enumerate(headers):
        hdr_cells[i].text = ""
        set_cell_shading(hdr_cells[i], "1B365D")
        set_cell_margins(hdr_cells[i], top=80, bottom=80, left=100, right=100)
        run = hdr_cells[i].paragraphs[0].add_run(text)
        run.bold = True
        run.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
        run.font.size = Pt(9.5)

    for r_idx, row_data in enumerate(rows):
        row = tbl.add_row()
        bg = "FFFFFF" if r_idx % 2 == 0 else "F8FAFC"
        for c_idx, val in enumerate(row_data):
            cell = row.cells[c_idx]
            cell.text = ""
            set_cell_shading(cell, bg)
            set_cell_margins(cell, top=60, bottom=60, left=100, right=100)
            run = cell.paragraphs[0].add_run(val)
            run.font.size = Pt(9)
            if c_idx == 0:
                run.bold = True

    if col_widths:
        for row in tbl.rows:
            for idx, w in enumerate(col_widths):
                row.cells[idx].width = Inches(w)

    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return tbl


# =============================================================================
# TITLE PAGE
# =============================================================================
t = doc.add_paragraph()
t.alignment = WD_ALIGN_PARAGRAPH.CENTER
t.paragraph_format.space_before = Pt(48)
rt = t.add_run("ServiceHub (.NET 10 ASP.NET Core MVC)")
rt.bold = True
rt.font.size = Pt(24)
rt.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)

st = doc.add_paragraph()
st.alignment = WD_ALIGN_PARAGRAPH.CENTER
rst = st.add_run("Viva Preparation Guide: Complete Code Flow & File Map")
rst.bold = True
rst.font.size = Pt(16)
rst.font.color.rgb = RGBColor(0x2B, 0x57, 0x9A)

desc = doc.add_paragraph()
desc.alignment = WD_ALIGN_PARAGRAPH.CENTER
desc.paragraph_format.space_before = Pt(16)
desc.add_run(
    "Designed specifically for Viva Examination:\n"
    "Trace every feature from Browser Click -> Controller -> Service -> Repository -> MySQL -> View.\n"
    "Know exactly WHICH file implements WHICH concept."
).font.size = Pt(11)

meta_tbl = add_table(
    ["Stack / Layer", "What ServiceHub Uses", "Primary Files / Folders"],
    [
        ("Web Framework", "ASP.NET Core MVC (.NET 10)", "ServiceHub.Web/Program.cs, Controllers/, Views/"),
        ("Auth & Users", "ASP.NET Core Identity + EF Core", "Extensions/IdentityServiceExtensions.cs, Data/ApplicationDbContext.cs, Controllers/AccountController.cs"),
        ("App DB Queries", "Dapper + MySqlConnector (Parameterized SQL)", "Data/MySqlConnectionFactory.cs, Data/Repositories/*.cs, Data/QueryText.cs"),
        ("Business Layer", "Domain Services + Session Store", "Services/ProviderServicesService.cs, Services/BookingService.cs, Services/BookingSessionStore.cs"),
        ("UI Composition", "Bootstrap 5, Layout, Partials, 5 ViewComponents, Tag Helpers", "Views/Shared/_Layout.cshtml, ViewComponents/, Views/_ViewImports.cshtml"),
        ("Client AJAX", "Vanilla JS Fetch API + Anti-Forgery Token", "wwwroot/js/servicehub-ajax.js, provider-crud.js, booking-ajax.js"),
        ("Automated Tests", "xUnit + WebApplicationFactory (51 tests)", "ServiceHub.Web.Tests/*.cs"),
    ],
    col_widths=[1.4, 2.3, 3.3],
)

doc.add_page_break()

# =============================================================================
# SECTION 0: BIG PICTURE & APP STARTUP FLOW
# =============================================================================
h1("0. Big Picture: How the Whole Application Starts & Routes Requests")

p_text(
    "If the examiner asks 'Walk me through what happens from app startup to a page loading', explain these 3 layers:",
    bold_prefix="How to explain in Viva: ",
)

h2("0.1 Startup & Middleware Pipeline (ServiceHub.Web/Program.cs)")
bullet("Lines 10-28 (DI Container Registration): Registers AddControllersWithViews(), AddDistributedMemoryCache(), AddSession() (cookie '.ServiceHub.Session', 30-min timeout, HttpOnly), AddServiceHubIdentity(...) (EF Core + Identity + Cookie + JWT + Google), MySqlConnectionFactory (Singleton), all 4 Repositories (Scoped), and both Services (ProviderServicesService, BookingService as Scoped).", bold_prefix="Service Registration: ")
bullet("Lines 38-49 (HTTP Pipeline Order): UseHttpsRedirection() -> UseRouting() -> UseSession() -> UseAuthentication() -> UseAuthorization() -> MapStaticAssets() -> MapControllerRoute('{controller=Home}/{action=Index}/{id?}').", bold_prefix="Middleware Order (CRITICAL): ")
bullet("Lines 51-66 (Startup DB & Seeding): In Development, auto-runs EF Core MigrateAsync() (or EnsureCreatedAsync() for InMemory tests), then calls IdentityDataSeeder.SeedRolesAndAdminAsync() to create Admin, Customer, ServiceProvider roles and the initial Admin user.", bold_prefix="Startup Seeding: ")

flow_box([
    "HTTP Request -> UseRouting() -> UseSession() -> UseAuthentication() -> UseAuthorization()",
    "   -> Attribute Route (e.g. [Route(\"ServiceProvider\")]) OR Default Route (Home/Index)",
    "   -> Controller Action -> Service Layer (optional) -> Repository (Dapper) OR UserManager (EF Core)",
    "   -> Razor View + _ViewStart.cshtml (_Layout.cshtml) -> ViewComponents (UserProfile, RoleSidebar)",
    "   -> HTML Response (or JSON if AJAX request)"
])

h2("0.2 Two-Database-Access Split (VERY IMPORTANT VIVA POINT)")
p_text(
    "ServiceHub intentionally uses TWO ORMs on the SAME MySQL database (servicehub_db):",
)
bullet("Used ONLY for ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserLogins, etc.) AND for managing database schema migrations (the 3 files in Data/Migrations/). Configured in Data/ApplicationDbContext.cs and Extensions/IdentityServiceExtensions.cs.", bold_prefix="1. Entity Framework Core: ")
bullet("Used for ALL business/application queries on ProviderServices and Bookings (and read-only joins against AspNetUsers/AspNetRoles for provider lookups & stats). Every Dapper call opens a connection via IMySqlConnectionFactory and uses parameterized SQL.", bold_prefix="2. Dapper: ")

h2("0.3 Role Redirect Hub (How Login Sends Users to Different Dashboards)")
p_text(
    "After login/registration (AccountController.cs lines 382-418) or visiting /Dashboard (DashboardController.cs lines 10-24), the app checks the user's role and redirects:"
)
bullet("Admin -> /Admin/Dashboard (AdminController)", bold_prefix="Role = Admin: ")
bullet("Customer -> /Customer/Dashboard (CustomerController)", bold_prefix="Role = Customer: ")
bullet("ServiceProvider -> /ServiceProvider/Dashboard (ServiceProviderController)", bold_prefix="Role = ServiceProvider: ")

doc.add_page_break()

# =============================================================================
# PART 1: SERVICE PROVIDER SIDE (COMPLETE FLOW)
# =============================================================================
h1("PART 1: Service Provider Side — Complete Code Flow & Files")
p_text(
    "Everything a Service Provider can do is protected by [Authorize(Roles = AppRoles.ServiceProvider)]. "
    "There are 2 controllers for Service Providers: ServiceProviderController (Dashboard, Services CRUD, Profile) and ProviderBookingsController (Assigned Bookings)."
)

h2("1.1 Service Provider Dashboard")
add_table(
    ["Step / Component", "Exact File & Symbol", "What Happens in Flow"],
    [
        ("Route Entry", "Controllers/ServiceProviderController.cs -> Dashboard() [HttpGet(\"Dashboard\")]", "Gets current ApplicationUser via UserManager, reads ClaimTypes.NameIdentifier as providerUserId."),
        ("Fetch Provider Services", "Services/ProviderServicesService.cs -> GetForProviderAsync() -> Data/Repositories/ProviderServiceRepository.cs", "Queries ProviderServices WHERE ProviderUserId = @ProviderUserId using Dapper. Note: catches MySqlException / InvalidOperationException so dashboard still loads with an error banner if DB is down."),
        ("View Rendered", "Views/ServiceProvider/Dashboard.cshtml", "Uses ServiceProviderDashboardViewModel. Renders top action button ('Assigned bookings'), invokes 2 ViewComponents, shows 3 KPI cards (Total, Active, Quick Add Modal trigger), and lists top 3 services + #addServiceModal."),
        ("ViewComponents Inside", "DashboardStatisticsViewComponent & RecentBookingsViewComponent", "Automatically query Bookings WHERE ProviderUserId = current user via BookingRepository.GetStatisticsAsync() and GetRecentAsync()."),
    ],
    col_widths=[1.4, 2.5, 3.1],
)

h2("1.2 Service Provider Offered Services CRUD (Non-AJAX + AJAX Flow)")
p_text(
    "A Service Provider can Create, Read, Update, and Delete their own services. Notice that ServiceProviderController supports BOTH standard MVC page posts AND AJAX JSON endpoints."
)

flow_box([
    "BROWSER (Views/ServiceProvider/Services.cshtml + wwwroot/js/provider-crud.js)",
    "  |-- Initial Page Load: GET /ServiceProvider/Services -> ServiceProviderController.Services()",
    "  |-- Create (AJAX): #addServiceForm submit -> POST /ServiceProvider/Services/CreateAjax",
    "  |-- Read One (AJAX): .btn-ajax-edit click -> GET /ServiceProvider/Services/Data/{id}",
    "  |-- Update (AJAX): #editServiceForm submit -> POST /ServiceProvider/Services/EditAjax/{id}",
    "  |-- Delete (AJAX): .btn-ajax-delete click -> modal -> POST /ServiceProvider/Services/DeleteAjax/{id}",
    "  |-- Reload Table (AJAX): GET /ServiceProvider/Services/Data -> renderServicesTable()",
    "         |",
    "         v",
    "ServiceProviderController -> ProviderServicesService -> ProviderServiceRepository (Dapper)",
    "         |",
    "         v",
    "MySQL Table: ProviderServices (scoped by AND ProviderUserId = @ProviderUserId)"
])

add_table(
    ["Operation", "Client-Side (JS / View)", "Server-Side (Controller -> Service -> Repo)"],
    [
        ("Create Service (AJAX)",
         "Views/ServiceProvider/Services.cshtml (#addServiceModal / #addServiceForm) + _ServiceFormFields.cshtml.\nprovider-crud.js intercepts submit -> calls ServiceHubAjax.request('/ServiceProvider/Services/CreateAjax', { method: 'POST', body: formData }).\nIf HTTP 400 with errors -> ServiceHubAjax.displayFormErrors(). On success -> closes modal, toast, calls reloadServicesList().",
         "ServiceProviderController.CreateServiceAjax(model)\n-> Checks ModelState (returns 400 + GetModelStateErrors() if invalid)\n-> ProviderServicesService.CreateAsync(RequireProviderUserId(), model)\n-> ProviderServiceRepository.CreateForProviderAsync()\n-> Dapper INSERT INTO ProviderServices ... SELECT LAST_INSERT_ID()."),
        ("Read / Refresh List (AJAX)",
         "provider-crud.js -> reloadServicesList() shows spinner row, fetches GET /ServiceProvider/Services/Data, builds HTML rows in renderServicesTable() using escapeHtml().",
         "ServiceProviderController.GetServicesData()\n-> ProviderServicesService.GetForProviderAsync(RequireProviderUserId())\n-> Returns JSON { success: true, services: [...] }."),
        ("Update Service (AJAX)",
         "Click .btn-ajax-edit -> openEditModal(id) calls GET /ServiceProvider/Services/Data/{id}, fills #editServiceForm inputs, opens #editServiceModal.\nSubmit -> POST /ServiceProvider/Services/EditAjax/{serviceId}.",
         "GetServiceDataById(id) & EditServiceAjax(id, model)\n-> ProviderServiceRepository.UpdateForProviderAsync(id, providerUserId, model)\n-> SQL: UPDATE ProviderServices SET ... WHERE Id = @Id AND ProviderUserId = @ProviderUserId (ownership enforced!)."),
        ("Delete Service (AJAX)",
         "Click .btn-ajax-delete -> opens #deleteServiceModal -> confirmDeleteBtn calls POST /ServiceProvider/Services/DeleteAjax/{id}.\nOn success -> fades out & removes <tr id='service-row-{id}'> from DOM.",
         "ServiceProviderController.DeleteServiceAjax(id)\n-> ProviderServiceRepository.DeleteForProviderAsync(id, providerUserId)\n-> SQL: DELETE FROM ProviderServices WHERE Id = @Id AND ProviderUserId = @ProviderUserId."),
        ("Standard (Non-AJAX) Fallbacks",
         "Views: CreateService.cshtml, EditService.cshtml, DeleteService.cshtml, Details.cshtml.",
         "ServiceProviderController: CreateService (GET/POST), EditService (GET/POST), DeleteService (GET), ConfirmDeleteService (POST), ServiceDetails (GET)."),
    ],
    col_widths=[1.3, 2.8, 2.9],
)

h2("1.3 Service Provider Profile Flow (Identity + Dapper + AJAX)")
p_text(
    "This is a classic viva question: 'Where is provider profile stored and updated?' "
    "Answer: Provider identity fields (FullName, PhoneNumber, Email) live in AspNetUsers (managed by EF Core UserManager), while service counts come from Dapper!"
)
bullet("GET /ServiceProvider/Profile -> ServiceProviderController.Profile() loads ApplicationUser via _userManager.GetUserAsync(User) AND service stats via _providerServices.GetForProviderAsync(), combines them into ProviderProfileViewModel -> renders Views/ServiceProvider/Profile.cshtml.", bold_prefix="Load Flow: ")
bullet("In Profile.cshtml, #providerProfileForm is intercepted by initProviderProfileAjax() in wwwroot/js/provider-crud.js -> sends POST /ServiceProvider/Profile/Update with X-Requested-With: XMLHttpRequest.", bold_prefix="AJAX Submit: ")
bullet("ServiceProviderController.UpdateProfile() detects isAjax, validates ModelState, updates user.FullName and user.PhoneNumber via _userManager.UpdateAsync(user), returns JSON. JS updates all .profile-display-name elements live without page refresh.", bold_prefix="Server Update: ")

h2("1.4 Service Provider Booking Management Flow (/ServiceProvider/Bookings)")
p_text(
    "Handled by Controllers/ProviderBookingsController.cs ([Authorize(Roles = AppRoles.ServiceProvider)], [Route(\"ServiceProvider/Bookings\")])."
)
add_table(
    ["Endpoint & Action", "Files Involved", "Flow & Business Rules"],
    [
        ("GET /ServiceProvider/Bookings\nIndex(status, search, page)",
         "ProviderBookingsController.Index\n-> IBookingRepository.GetProviderBookingsAsync\n-> Views/ProviderBookings/Index.cshtml\n-> Views/Shared/_BookingList.cshtml",
         "Passes CurrentUserId.Require(User) so Dapper filters WHERE b.ProviderUserId = @OwnerId. Supports filtering by status, search term, and pagination."),
        ("GET /ServiceProvider/Bookings/{id}\nDetails(id)",
         "ProviderBookingsController.Details\n-> IBookingRepository.GetProviderBookingAsync\n-> Views/ProviderBookings/Details.cshtml",
         "Queries WHERE b.Id = @Id AND b.ProviderUserId = @ProviderUserId. View checks BookingStatuses.CanProviderSet(Model.Status, ...) to render only valid action buttons (Accept, Reject, Mark in progress, Mark completed)."),
        ("POST /ServiceProvider/Bookings/{id}/Status\nStatus(id, status)",
         "Views/ProviderBookings/Details.cshtml (form.js-booking-action)\n-> wwwroot/js/booking-ajax.js\n-> ProviderBookingsController.Status\n-> BookingService.UpdateProviderStatusAsync\n-> BookingRepository.UpdateProviderStatusAsync",
         "Inside a MySQL transaction (SELECT ... FOR UPDATE), verifies ownership AND checks BookingStatuses.CanProviderSet(current, next):\n• Pending -> Accepted or Rejected\n• Assigned -> Accepted or Rejected\n• Accepted -> InProgress\n• InProgress -> Completed\nReturns JSON when AJAX (WantsJson()), or TempData + RedirectToAction when standard POST."),
    ],
    col_widths=[1.8, 2.3, 2.9],
)

doc.add_page_break()

# =============================================================================
# PART 2: ADMIN SIDE (COMPLETE FLOW)
# =============================================================================
h1("PART 2: Admin Side — Complete Code Flow & Files")
p_text(
    "All Admin routes are protected by [Authorize(Roles = AppRoles.Admin)]. "
    "Admin capabilities are split across 3 controllers: AdminController, AdminBookingsController, and AdminProvidersController."
)

h2("2.1 Admin Dashboard (/Admin/Dashboard)")
bullet("Controllers/AdminController.cs inherits from RoleDashboardControllerBase.cs. Calling Dashboard() calls ShowDashboardAsync(AppRoles.Admin), which loads the signed-in user via UserManager and returns Views/Admin/Dashboard.cshtml with DashboardViewModel.", bold_prefix="Controller Flow: ")
bullet("Views/Admin/Dashboard.cshtml renders quick buttons to Bookings (/Admin/Bookings) and Providers (/Admin/Providers), then invokes @await Component.InvokeAsync(\"DashboardStatistics\") and @await Component.InvokeAsync(\"RecentBookings\").", bold_prefix="View & ViewComponents: ")
bullet("In BookingRepository.GetStatisticsAsync(), when role == AppRoles.Admin, a single SQL query computes 6 platform-wide KPIs: TotalCustomers, TotalServiceProviders, ActiveServices, TotalBookings, PendingBookings, CompletedBookings.", bold_prefix="Admin Statistics SQL: ")

h2("2.2 Admin Booking Management & Provider Assignment (/Admin/Bookings)")
add_table(
    ["Action / Route", "File Flow", "What Happens Under the Hood"],
    [
        ("GET /Admin/Bookings\nAdminBookingsController.Index",
         "AdminBookingsController -> IBookingRepository.GetAllBookingsAsync -> Views/AdminBookings/Index.cshtml -> Views/Shared/_BookingList.cshtml",
         "Uses ownerSql = '1 = 1' in BookingRepository.QueryPageAsync so Admin sees ALL customers' and providers' bookings, filterable by status/search/page."),
        ("GET /Admin/Bookings/{id}\nAdminBookingsController.Details",
         "AdminBookingsController -> IBookingRepository.GetBookingByIdAsync + IProviderRepository.GetActiveProvidersAsync -> Views/AdminBookings/Details.cshtml",
         "Loads full booking details + list of non-locked Service Providers (ProviderOptionViewModel) for the assignment dropdown. Dropdown renders only if BookingStatuses.CanAdminAssign(booking.Status) is true (Pending or Assigned)."),
        ("POST /Admin/Bookings/{id}/Assign\nAdminBookingsController.Assign",
         "Details.cshtml (form.js-booking-action) -> booking-ajax.js -> AdminBookingsController.Assign -> BookingService.AssignProviderAsync -> BookingRepository.AssignProviderAsync",
         "Validates AssignBookingFormViewModel ([Required] ProviderUserId). BookingService checks booking exists and status is Pending/Assigned. BookingRepository runs UPDATE Bookings INNER JOIN AspNetUsers/AspNetUserRoles/AspNetRoles to guarantee the selected user actually holds the SERVICEPROVIDER role and is not locked out, then sets ProviderUserId and Status = 'Assigned'."),
    ],
    col_widths=[1.7, 2.4, 2.9],
)

h2("2.3 Admin Provider Management & Service Moderation (/Admin/Providers)")
add_table(
    ["Action / Route", "File Flow", "What Happens Under the Hood"],
    [
        ("GET /Admin/Providers\nAdminProvidersController.Index",
         "AdminProvidersController -> IProviderRepository.GetAllProvidersAsync -> Views/AdminProviders/Index.cshtml",
         "ProviderRepository joins AspNetUsers + AspNetUserRoles + AspNetRoles (NormalizedName = 'SERVICEPROVIDER') and counts active services per provider."),
        ("GET /Admin/Providers/{id}\nAdminProvidersController.Details",
         "AdminProvidersController -> IProviderRepository.GetProviderDetailsAsync(id) + IProviderServiceRepository.GetForProviderAsync(id) -> Views/AdminProviders/Details.cshtml",
         "Shows provider profile summary (Active/Locked status, joined date, service counts) and a table of all their offered services with Activate/Deactivate buttons."),
        ("POST /Admin/Services/{id}/Availability\nAdminProvidersController.SetAvailability",
         "Details.cshtml (form.js-booking-action) -> booking-ajax.js -> AdminProvidersController.SetAvailability -> IServiceRepository.SetActiveStatusAsync",
         "Note the absolute route [HttpPost(\"/Admin/Services/{id:long}/Availability\")]. Updates ProviderServices.IsActive = @IsActive in ServiceRepository. Returns JSON for AJAX or TempData redirect for normal POST."),
    ],
    col_widths=[1.8, 2.4, 2.8],
)

h2("2.4 Where Does the Initial Admin Account Come From?")
p_text(
    "There is NO public signup for Admin. RegisterViewModel and AccountController.Register validate against AppRoles.SelfServiceRoles (only Customer and ServiceProvider). "
    "Instead, at startup Program.cs line 66 calls Data/IdentityDataSeeder.SeedRolesAndAdminAsync(), which:"
)
bullet("1. Ensures Admin, Customer, ServiceProvider roles exist in AspNetRoles.")
bullet("2. Migrates any legacy 'Provider' role users to 'ServiceProvider'.")
bullet("3. Reads InitialAdmin:Email and InitialAdmin:Password from User Secrets / IConfiguration and creates + assigns the Admin user idempotently.")

doc.add_page_break()

# =============================================================================
# PART 3: CUSTOMER, SERVICE CATALOG & AUTHENTICATION FLOWS
# =============================================================================
h1("PART 3: Customer Side, Service Catalog & Auth Flows")

h2("3.1 Public Service Catalog & AJAX Search (/Services)")
p_text("Handled by Controllers/ServicesController.cs ([AllowAnonymous], [Route(\"Services\")]):")
bullet("GET /Services -> ServicesController.Index(search, category, page) calls IServiceRepository.SearchServicesAsync(ActiveOnly = true). ServiceRepository filters ps.IsActive = 1 AND provider not locked out, applies LIKE search + category filter + pagination (9 per page), and renders Views/Services/Index.cshtml.", bold_prefix="Initial Browse: ")
bullet("On Services/Index.cshtml, the left sidebar invokes @await Component.InvokeAsync(\"ServiceCategories\", new { selected = Model.Category }). Submitting #service-search-form is intercepted by wwwroot/js/booking-ajax.js -> calls GET /Services/SearchData?search=...&category=... -> ServiceRepository returns JSON -> JS dynamically replaces #service-results cards.", bold_prefix="AJAX Search: ")
bullet("GET /Services/{id} -> ServicesController.Details(id) -> ServiceRepository.GetServiceDetailsAsync(id) -> renders Views/Services/Details.cshtml with a 'Book now' button for Customers/Anonymous users.", bold_prefix="Service Details: ")

h2("3.2 Customer Booking Workflow (Session + Transaction + Price Security)")
p_text(
    "This is one of the strongest parts of the project for a viva! Trace the exact 5-step flow from clicking 'Book now' to booking confirmation:"
)

flow_box([
    "1. Click 'Book now' -> GET /Services/{id}/Book (ServicesController.Book)",
    "   -> Verifies active service exists in DB -> BookingSessionStore.Save(Session, BookingDraft{ServiceId})",
    "   -> If Customer: redirect /Customer/Bookings/Create | If Anonymous: /Account/Login | Else: AccessDenied",
    "2. GET /Customer/Bookings/Create (CustomerBookingsController.Create)",
    "   -> Reads BookingDraft from Session -> fetches Service details for display -> renders Create.cshtml",
    "3. POST /Customer/Bookings/Draft (CustomerBookingsController.SaveDraft)",
    "   -> Validates BookingFormViewModel -> BookingSessionStore.Save(Session, full draft) -> redirect Review",
    "4. GET /Customer/Bookings/Review -> renders Review.cshtml (#confirm-booking-form.js-booking-action)",
    "5. POST /Customer/Bookings/Confirm (booking-ajax.js -> CustomerBookingsController.Confirm)",
    "   -> BookingService.CreateFromSessionAsync(CurrentUserId, HttpContext.Session)",
    "   -> BookingRepository.CreateBookingAsync() in MySQL Transaction (FOR UPDATE):",
    "        * Re-reads Price & ProviderUserId from ProviderServices (NEVER trusts browser price/provider!)",
    "        * Checks provider not locked out & checks no duplicate booking at same date/time",
    "        * INSERT INTO Bookings (..., PriceSnapshot = service.Price, Status = 'Pending')",
    "   -> BookingSessionStore.Clear(Session) -> returns JSON { id } -> JS redirects to /Customer/Bookings/{id}"
])

h2("3.3 Customer Dashboard, Booking History & Cancellation")
bullet("CustomerController.Dashboard() reads BookingSessionStore.Get(HttpContext.Session); if a ServiceId draft exists in session, it sets ViewData[\"ContinueServiceId\"] so Views/Customer/Dashboard.cshtml shows a 'Continue booking' alert banner.", bold_prefix="Dashboard Draft Reminder: ")
bullet("CustomerBookingsController.Index() & Data() call IBookingRepository.GetCustomerBookingsAsync(CurrentUserId.Require(User), ...). Details(id) verifies CustomerUserId.", bold_prefix="History & Details: ")
bullet("POST /Customer/Bookings/{id}/Cancel (and CancelAjax) -> BookingService.CancelAsync -> BookingRepository.CancelForCustomerAsync (transaction FOR UPDATE). BookingStatuses.CanCustomerCancel() allows cancel ONLY when status is Pending, Assigned, or Accepted (once InProgress or Completed, customer cannot cancel).", bold_prefix="Cancel Rules: ")

h2("3.4 Authentication, Password Reset, Google OAuth & JWT API")
add_table(
    ["Auth Feature", "Exact Files", "Flow Summary"],
    [
        ("Cookie Login / Register / Logout",
         "Controllers/AccountController.cs\nViews/Account/Login.cshtml, Register.cshtml\nModels/ViewModels/LoginViewModel.cs, RegisterViewModel.cs",
         "Login uses _signInManager.PasswordSignInAsync(..., lockoutOnFailure: true) (5 fails = 15 min lock). Register restricts Role to Customer or ServiceProvider (AppRoles.SelfServiceRoles), creates ApplicationUser, assigns role (rolls back user if AddToRole fails), signs in, redirects to role dashboard."),
        ("Forgot / Reset Password",
         "AccountController (ForgotPassword, ResetPassword)\nServices/IAppEmailSender.cs, LoggingEmailSender.cs",
         "Generates Identity reset token + callback URL, sends via LoggingEmailSender (logs link in console/output so user can test without SMTP), ResetPasswordAsync also clears lockout end date."),
        ("Google External Login",
         "Extensions/IdentityServiceExtensions.cs (lines 96-106)\nAccountController (ExternalLogin, ExternalLoginCallback)",
         "If Authentication:Google:ClientId & ClientSecret exist in config, AddGoogle() enables the Google button on Login.cshtml. Callback auto-creates Customer account on first Google login and links external login via AddLoginAsync."),
        ("JWT Bearer API",
         "Controllers/Api/AuthController.cs\nServices/JwtTokenService.cs\nOptions/JwtOptions.cs",
         "POST /api/auth/token validates email/password via SignInManager and returns a 60-minute HMAC-SHA256 Bearer token. GET /api/auth/me requires [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]."),
    ],
    col_widths=[1.4, 2.3, 3.3],
)

doc.add_page_break()

# =============================================================================
# PART 4: VIVA TOPIC-TO-FILE QUICK LOOKUP (ALL STUDENT REQUESTED TOPICS)
# =============================================================================
h1("PART 4: Viva Topic-to-File Locator ('Where is X Implemented?')")
p_text(
    "When the examiner picks a topic from your syllabus or codebase and asks 'Show me where you implemented this and how it flows', use this exact lookup:"
)

h2("4.1 AJAX (Fetch API + Anti-Forgery + Dual Responses)")
bullet("wwwroot/js/servicehub-ajax.js (Core Utility Module): Defines ServiceHubAjax IIFE. Key methods: getAntiForgeryToken() reads input[name='__RequestVerificationToken'], request(url, options) wraps fetch() and automatically injects headers 'Accept: application/json', 'X-Requested-With: XMLHttpRequest', and 'RequestVerificationToken', handles 401/403/400/404/500, manages loading button state (setButtonLoading), renders field errors (displayFormErrors), and shows Bootstrap toasts (showNotification).", bold_prefix="1. Shared AJAX Wrapper: ")
bullet("wwwroot/js/provider-crud.js: Handles Provider Services modal Add/Edit/Delete + table reload + Provider Profile AJAX update.", bold_prefix="2. Provider CRUD JS: ")
bullet("wwwroot/js/booking-ajax.js: Handles Catalog Search (#service-search-form -> /Services/SearchData) AND attaches a reusable submit handler to every form having class .js-booking-action (used on Customer Confirm, Customer Cancel, Provider Status Update, Admin Assign Provider, and Admin Toggle Service Availability!).", bold_prefix="3. Catalog & Booking JS: ")
bullet("Controllers detect AJAX either via dedicated *Ajax endpoints (ServiceProviderController.CreateServiceAjax, EditServiceAjax, DeleteServiceAjax) OR via WantsJson() checking X-Requested-With == 'XMLHttpRequest' / Accept: application/json (ProviderBookingsController, CustomerBookingsController, AdminBookingsController, AdminProvidersController).", bold_prefix="4. Backend Dual Pattern: ")

h2("4.2 ViewComponents (5 Components + Exact Call Sites)")
add_table(
    ["ViewComponent Class", "View File", "Data Source", "Where Invoked (@await Component.InvokeAsync)"],
    [
        ("ViewComponents/UserProfileViewComponent.cs",
         "Views/Shared/Components/UserProfile/Default.cshtml",
         "UserManager<ApplicationUser>.GetUserAsync()",
         "Views/Shared/_Layout.cshtml line 76 (sidebar for all authenticated users)"),
        ("ViewComponents/RoleSidebarViewComponent.cs",
         "Views/Shared/Components/RoleSidebar/Default.cshtml",
         "ClaimsPrincipal role switch (Admin / ServiceProvider / Customer links)",
         "Views/Shared/_Layout.cshtml line 77 (role navigation sidebar)"),
        ("ViewComponents/DashboardStatisticsViewComponent.cs",
         "Views/Shared/Components/DashboardStatistics/Default.cshtml",
         "IBookingRepository.GetStatisticsAsync(role, userId)",
         "Admin/Dashboard.cshtml, Customer/Dashboard.cshtml, ServiceProvider/Dashboard.cshtml"),
        ("ViewComponents/RecentBookingsViewComponent.cs",
         "Views/Shared/Components/RecentBookings/Default.cshtml",
         "IBookingRepository.GetRecentAsync(role, userId, 5)",
         "Admin/Dashboard.cshtml, Customer/Dashboard.cshtml, ServiceProvider/Dashboard.cshtml"),
        ("ViewComponents/ServiceCategoriesViewComponent.cs",
         "Views/Shared/Components/ServiceCategories/Default.cshtml",
         "IServiceRepository.GetActiveCategoriesAsync()",
         "Views/Services/Index.cshtml line 15 (category filter sidebar)"),
    ],
    col_widths=[1.8, 1.9, 1.6, 1.7],
)

h2("4.3 Dapper Flow")
bullet("Data/IMySqlConnectionFactory.cs & Data/MySqlConnectionFactory.cs: Reads ConnectionStrings:DefaultConnection and creates MySqlConnection instances (registered as Singleton in Program.cs line 22).", bold_prefix="Connection Factory: ")
bullet("Data/QueryText.cs: Contains shared SQL pagination/LIKE escaping helpers (Page, PageSize, LikeTerm) so SQL queries stay safe against wildcards and bad page numbers.", bold_prefix="Query Helpers: ")
bullet("Repositories open connection with 'await using var connection = ConnectionFactory.CreateConnection(); await connection.OpenAsync(cancellationToken);' and pass 'new CommandDefinition(sql, paramObj, transaction, cancellationToken: cancellationToken)' to Dapper methods: QueryAsync<T>, QuerySingleOrDefaultAsync<T>, ExecuteScalarAsync<long> (with SELECT LAST_INSERT_ID()), and ExecuteAsync.", bold_prefix="Execution Pattern: ")
bullet("Multi-step operations like CreateBookingAsync, UpdateProviderStatusAsync, and CancelForCustomerAsync run inside DapperGenericRepository.ExecuteInTransactionAsync() using MySQL row locking (SELECT ... FOR UPDATE) + Commit/Rollback.", bold_prefix="Transactions: ")

h2("4.4 Generic Repository Flow & Inheritance")
add_table(
    ["Layer / File", "Role in Repository Hierarchy", "Important Methods"],
    [
        ("Data/Repositories/Interfaces/IRepository.cs",
         "Generic contract IRepository<T, TKey>",
         "GetByIdAsync, GetAllAsync, AddAsync, InsertAsync, UpdateAsync, DeleteAsync"),
        ("Data/Repositories/DapperGenericRepository.cs",
         "Abstract base class implementing common Dapper CRUD + transaction helper",
         "Implements GetByIdAsync, GetAllAsync, AddAsync (delegates to InsertAsync), DeleteAsync, ExecuteInTransactionAsync. Leaves InsertAsync & UpdateAsync abstract so subclasses supply exact column SQL."),
        ("Data/Repositories/ProviderServiceRepository.cs",
         "Inherits DapperGenericRepository<ProviderService, long>, implements IProviderServiceRepository",
         "Overrides InsertAsync/UpdateAsync + adds ownership-scoped GetForProviderAsync, GetByIdForProviderAsync, CreateForProviderAsync, UpdateForProviderAsync, DeleteForProviderAsync."),
        ("Data/Repositories/BookingRepository.cs",
         "Inherits DapperGenericRepository<Booking, long>, implements IBookingRepository",
         "Overrides InsertAsync/UpdateAsync + adds transactional CreateBookingAsync, UpdateProviderStatusAsync, CancelForCustomerAsync, AssignProviderAsync, GetRecentAsync, GetStatisticsAsync, paged queries."),
        ("Data/Repositories/ServiceRepository.cs & ProviderRepository.cs",
         "Do NOT inherit DapperGenericRepository (implement IServiceRepository & IProviderRepository directly)",
         "Why? They return multi-table JOIN view models (ProviderServices + AspNetUsers + AspNetUserRoles), not single-table CRUD entities."),
    ],
    col_widths=[1.9, 2.3, 2.8],
)

h2("4.5 Sessions Flow")
bullet("Program.cs lines 11-20 & 40: AddDistributedMemoryCache() + AddSession(IdleTimeout = 30 min, Cookie.Name = '.ServiceHub.Session', HttpOnly = true, IsEssential = true) + app.UseSession() placed BEFORE UseAuthentication().", bold_prefix="1. Configuration: ")
bullet("Models/BookingDraft.cs: Stores only ServiceId, BookingDate, PreferredTime, Address, City, Notes (NO Price!).", bold_prefix="2. Draft Model: ")
bullet("Services/BookingSessionStore.cs: Static helper with Get(ISession), Save(ISession, BookingDraft), Clear(ISession) using System.Text.Json serialization under session key 'BookingDraft'.", bold_prefix="3. Session Store Helper: ")
bullet("Lifecycle: Written in ServicesController.Book (initial ServiceId) -> read & updated in CustomerBookingsController.Create & SaveDraft -> read in Review -> converted to DB row & cleared in BookingService.CreateFromSessionAsync() -> checked in CustomerController.Dashboard for the 'Continue booking' banner.", bold_prefix="4. Lifecycle Across Controllers: ")

h2("4.6 Tag Helpers")
bullet("Views/_ViewImports.cshtml line 3: '@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers' enables built-in MVC Tag Helpers across all Razor views.", bold_prefix="Global Activation: ")
bullet("Navigation Tag Helpers: asp-controller, asp-action, asp-route-id, asp-area (used in _Layout.cshtml, _LoginPartial.cshtml, Services/Index.cshtml, RoleSidebar/Default.cshtml).", bold_prefix="Links & Routing: ")
bullet("Form & Model Binding Tag Helpers: asp-for, asp-validation-for, asp-validation-summary, method='post' (auto-generates hidden __RequestVerificationToken in MVC forms!). Seen in Account/Login.cshtml, CustomerBookings/Create.cshtml, ServiceProvider/_ServiceFormFields.cshtml.", bold_prefix="Forms & Validation: ")
bullet("Partial & Asset Tag Helpers: <partial name=\"_LoginPartial\" />, <partial name=\"_NotificationPartial\" />, <partial name=\"_BookingStatusBadge\" model=\"...\" />, and asp-append-version=\"true\" on CSS/JS links for cache-busting.", bold_prefix="Partials & Static Assets: ")

h2("4.7 Layout, Sections & Shared Partials")
bullet("Views/_ViewStart.cshtml sets 'Layout = \"_Layout\";' automatically for every view.", bold_prefix="ViewStart: ")
bullet("Views/Shared/_Layout.cshtml defines the shared shell: sticky navbar (Home, Browse, Provider Services, Privacy, _LoginPartial), optional header banner driven by ViewData[\"HeaderTitle\"] / ViewData[\"HeaderSubtitle\"] + @RenderSection(\"HeaderActions\", required: false), <main> container with _NotificationPartial + conditional 3-col sidebar (UserProfile + RoleSidebar) / 9-col @RenderBody() when authenticated (or full-width @RenderBody() when anonymous), footer, and @await RenderSectionAsync(\"Scripts\", required: false) at bottom so page-specific JS loads after jQuery, Bootstrap, and servicehub-ajax.js.", bold_prefix="_Layout.cshtml Structure: ")
bullet("Shared Partials in Views/Shared/: _LoginPartial.cshtml (role-based dropdown & logout form), _NotificationPartial.cshtml (renders TempData alerts + #servicehub-alert-container for AJAX toasts), _BookingList.cshtml, _BookingStatusBadge.cshtml, _StatCard.cshtml, _ValidationScriptsPartial.cshtml.", bold_prefix="Shared Partials: ")

h2("4.8 ASP.NET Core Identity Customization")
bullet("Custom User Entity: Models/ApplicationUser.cs extends IdentityUser with FullName and CreatedAtUtc.", bold_prefix="1. Extended User Table: ")
bullet("DbContext & Schema: Data/ApplicationDbContext.cs inherits IdentityDbContext<ApplicationUser>, adds DbSet<ProviderService>, DbSet<Booking>, check constraints, and indexes.", bold_prefix="2. Custom DbContext: ")
bullet("Centralized Identity Config: Extensions/IdentityServiceExtensions.cs configures password complexity (length >= 8, digit, upper, lower), lockout (5 attempts -> 15 min), cookie paths (/Account/Login, /Account/AccessDenied, 8h sliding), JWT Bearer, and Google OAuth.", bold_prefix="3. Policy & Auth Schemes: ")
bullet("Custom MVC UI (No Scaffolded Areas/Identity Pages): Instead of default Identity Razor Pages, all auth UI is custom MVC in Controllers/AccountController.cs + Views/Account/*.cshtml (Login, Register, ForgotPassword, ResetPassword, AccessDenied) matching Bootstrap 5 design + password visibility toggle in servicehub-ajax.js.", bold_prefix="4. Custom Auth UI: ")
bullet("Roles & Seeder: Models/AppRoles.cs (Admin, Customer, ServiceProvider) + Data/IdentityDataSeeder.cs.", bold_prefix="5. Roles & Seeding: ")

doc.add_page_break()

# =============================================================================
# PART 5: TOP VIVA QUESTIONS & READY-TO-SPEAK ANSWERS
# =============================================================================
h1("PART 5: Top Viva Questions & Ready Answers")

qas = [
    ("Q1: Why did you use BOTH Entity Framework Core and Dapper?",
     "EF Core manages ASP.NET Core Identity tables (AspNetUsers, AspNetRoles) and schema migrations (Data/Migrations/). Dapper handles all application queries on ProviderServices and Bookings (Services, Bookings, Stats) via parameterized SQL for speed and explicit SQL control. Neither touches the other's responsibility."),
    ("Q2: How is CSRF / Anti-Forgery protection handled in your AJAX calls?",
     "MVC forms emit a hidden __RequestVerificationToken input (via Form Tag Helper or @Html.AntiForgeryToken()). In wwwroot/js/servicehub-ajax.js, ServiceHubAjax.getAntiForgeryToken() reads that token and automatically sends it in the 'RequestVerificationToken' HTTP header on every fetch() call. Controllers enforce it with [ValidateAntiForgeryToken]."),
    ("Q3: How do you stop a user from changing the service price in browser DevTools before booking?",
     "The price is NEVER stored in BookingDraft (session) and NEVER read from the form POST on confirmation. In BookingRepository.CreateBookingAsync(), inside a MySQL transaction (SELECT ... FOR UPDATE), the server re-reads Price and ProviderUserId directly from the ProviderServices table and saves it as PriceSnapshot."),
    ("Q4: How do you stop one Service Provider from editing/deleting another provider's service or booking?",
     "We NEVER trust a provider ID from the form/URL. Controllers read the authenticated user's ID from ClaimTypes.NameIdentifier (RequireProviderUserId() / CurrentUserId.Require(User)) and pass it to SQL queries that always include 'AND ProviderUserId = @ProviderUserId'."),
    ("Q5: Why does one controller action like ProviderBookingsController.Status work for both AJAX and normal form posts?",
     "It checks WantsJson() (inspecting X-Requested-With == 'XMLHttpRequest' or Accept: application/json). If AJAX, it returns Ok/StatusCode JSON; otherwise it sets TempData and returns RedirectToAction(). This gives progressive enhancement."),
    ("Q6: Why is app.UseSession() placed before app.UseAuthentication() in Program.cs?",
     "Session middleware must execute earlier in the pipeline so HttpContext.Session is populated and available to authentication/controller logic and downstream components during the request."),
    ("Q7: Why didn't ServiceRepository and ProviderRepository inherit DapperGenericRepository?",
     "DapperGenericRepository<T, TKey> is designed for single-table entity CRUD (used by ProviderServiceRepository and BookingRepository). ServiceRepository and ProviderRepository run read-only multi-table JOIN projections across ProviderServices, AspNetUsers, and AspNetUserRoles, so injecting IMySqlConnectionFactory directly keeps them clean without forcing unused Insert/Update/Delete methods."),
    ("Q8: What is the difference between a Partial View and a ViewComponent in your project?",
     "Partials like _BookingStatusBadge.cshtml or _StatCard.cshtml only render HTML from a model already passed by the parent view. ViewComponents like DashboardStatisticsViewComponent or ServiceCategoriesViewComponent have their own C# class with Dependency Injection (e.g., IBookingRepository, UserManager) to fetch data independently and render Default.cshtml."),
]

for q, a in qas:
    p_text(q, bold_prefix="")
    # bold the question
    doc.paragraphs[-1].runs[0].bold = True
    doc.paragraphs[-1].runs[0].font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)
    p_text(a, bold_prefix="Answer: ")

doc.save(OUTPUT)
print(f"Saved: {OUTPUT}")
