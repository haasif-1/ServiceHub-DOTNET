# ServiceHub

University semester project: an ASP.NET Core MVC app on .NET 10 for finding and offering local services. This phase adds ASP.NET Core Identity with cookie login, JWT API tokens, Google sign-in, password reset, and account lockout.

## Run locally

```bash
dotnet tool restore
dotnet restore
dotnet build
dotnet test
dotnet run --project ServiceHub.Web
```

Development currently uses an in-memory store so the site starts without MySQL. Accounts reset when the process stops.

### MySQL and initial Admin account

1. Create the `servicehub_db` database in MySQL/phpMyAdmin.
2. Store the connection string and initial Admin credentials in User Secrets (do not commit them):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=servicehub_db;User=your_mysql_user;Password=your_mysql_password;" --project ServiceHub.Web
dotnet user-secrets set "UseInMemoryDatabase" "false" --project ServiceHub.Web
dotnet user-secrets set "InitialAdmin:Email" "admin@example.com" --project ServiceHub.Web
dotnet user-secrets set "InitialAdmin:Password" "replace-with-a-strong-password" --project ServiceHub.Web
```

The Admin password must be at least 8 characters and contain uppercase, lowercase, and numeric characters.

3. Apply the initial migration with `dotnet ef database update`, then run the app. In Development it applies any pending EF Core migrations and idempotently seeds the `Admin`, `Customer`, and `ServiceProvider` roles plus the configured initial Admin account. If either Admin setting is missing, the Admin account is not created.

The Admin email and password are read only from secure configuration. Public registration permits `Customer` and `ServiceProvider` accounts only.

### Service Provider services

Service Providers can create, view, edit, activate/deactivate, and delete their own offered services from `/ServiceProvider/Dashboard`. Services are stored in MySQL with Dapper and linked to the Identity user by a foreign key. Identity and schema migrations remain managed by EF Core. Providers must use the MySQL-backed Development configuration above; their service queries are always scoped to the signed-in Identity user.

The versioned `AddProviderServices` migration creates the services table. In Development it is applied on startup; in other environments, apply migrations before deployment as described above. No profile or Identity account delete operation is included in this phase.

### JWT API

```bash
dotnet user-secrets set "Jwt:Key" "replace-with-a-long-random-development-key" --project ServiceHub.Web
```

Then `POST /api/auth/token` with `{ "email": "...", "password": "..." }`. Send the returned token as `Authorization: Bearer ...` to `GET /api/auth/me`.

### Google sign-in

Create an OAuth client in Google Cloud. Authorized redirect URI:

`https://localhost:<port>/signin-google`

```bash
dotnet user-secrets set "Authentication:Google:ClientId" "your-client-id" --project ServiceHub.Web
dotnet user-secrets set "Authentication:Google:ClientSecret" "your-client-secret" --project ServiceHub.Web
```

The Google button appears on the login page only after both values are set.

## Booking workflow

Customers browse `/Services`, open a service detail page, and click **Book Now**.  The booking form saves a draft to ASP.NET Core session on each step and never trusts client-submitted prices — the final price is re-fetched from MySQL by `BookingService` before the booking is persisted.

Allowed customer actions: create, review, confirm, cancel (before work starts), view history.

Provider actions: accept, reject, mark in-progress, mark completed.

Admin actions: view all bookings, assign a provider (moves status to Assigned).

---

## Development logs

| Date | Topic | File |
|------|-------|------|
| 2026-11-30 | PROMPT 05 — Major System Expansion (45–50 % coverage) | [2026-11-30-ServiceHub-Development-Log.docx](Documentation/Development-Logs/2026-11-30-ServiceHub-Development-Log.docx) |
| 2026-12-19 | PROMPT 06 — SignalR, caching, test expansion, and 75% coverage audit | [2026-12-19-ServiceHub-Development-Log.docx](Documentation/Development-Logs/2026-12-19-ServiceHub-Development-Log.docx) |

Logs cover: completed features, files created/modified, database schema, repository pattern, session management, security decisions, test coverage, and coverage matrix.

---

## Identity behaviour

- Register and login use cookie authentication and anti-forgery tokens.
- Accounts lock for 15 minutes after 5 failed password attempts.
- Password reset emails are written to the application log in this phase. Use the logged link to open `/Account/ResetPassword`.
- New users choose Customer or ServiceProvider. Admin is not publicly selectable; the initial Admin account is created only when both secure configuration values are present.

