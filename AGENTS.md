# MDMS repository guide

MDMS is the Meter Data Management System built by Group 4. The React frontend remains the UI while authentication, profile, Zone Admin, and selected Enterprise workflows are served by the ASP.NET Core API. Remaining mock-backed features are transitioned incrementally.

## Project rules from previous discussions

- Use the existing React frontend to determine required routes, screens, fields, and behavior before designing backend endpoints. Keep backend work focused on those requirements and make frontend changes as needed to connect the existing screens.
- Keep the UI in React and expose backend functionality through HTTP APIs. Use the existing frontend routes for navigation and password reset links.
- Plan backend work in four sections: auth, end-user, zone, and enterprise. Keep changes scoped by section so the team can manage the work in Git. Backend task breakdowns should account for the completed Phase 1 frontend.
- Replace `db.json` incrementally. Switch a feature to its backend API when its required data and operations are ready. Keep the remaining mock-backed features runnable during the transition.
- Start new implementation work by inspecting the relevant frontend and backend code and outlining the proposed approach. When the user asks to plan or inspect first, wait for their go-ahead before writing implementation code.
- Keep application files under `Frontend/` and `Backend/`. Keep repository-wide guidance and tooling configuration at the root where appropriate. Preserve intentional scaffold folders with `.gitkeep` until they have tracked files.
- Use Neon PostgreSQL for the project database. Consult the installed Neon skills for database work and preserve existing Neon configuration during setup.
- For password recovery, send the reset link by email, open the React reset screen from that link, and reset the account associated with the email and token. Preserve the missing-account message on reset submission.

## Technology

| Area | Tools in this repository |
| --- | --- |
| Frontend | React, TypeScript, Vite, React Router, and plain CSS |
| UI and data | Lucide React icons, Recharts, Axios, and shared light/dark theme styles |
| Mock API | JSON Server, tracked `db.json`, and Node.js seed scripts |
| Backend | C#, .NET 10, ASP.NET Core controllers, and ASP.NET Core Identity |
| Persistence | EF Core, Npgsql, and Neon PostgreSQL |
| Password reset email | Resend |
| Tooling | npm, ESLint, the .NET CLI, EF Core CLI, and Neon CLI and environment tooling |

## Project layout

```text
MDMS/
├── README.md
├── AGENTS.md
├── Frontend/
│   ├── public/
│   ├── scripts/                 Demo data generators for enterprise and end-user
│   ├── src/
│   │   ├── app/                 Route definitions
│   │   ├── assets/
│   │   ├── features/
│   │   │   ├── auth/            Login and password recovery
│   │   │   ├── end-user/        Consumer dashboard, bills, readings, alerts, profile
│   │   │   ├── zone/            Zone dashboard, meters, users, reports, alerts, settings
│   │   │   └── enterprise/      Zones, meters, roles, analytics, alerts, audit, settings
│   │   ├── services/            Shared HTTP client for mock data
│   │   └── shared/              Components, layouts, theme, and context
│   ├── db.json
│   └── PHASE_1_REPORT.md
├── Backend/
│   ├── MDMS.API/
│   │   ├── Controllers/Auth/    Authentication endpoints
│   │   ├── Development/         Development consumer and meter-history seeder
│   │   ├── Identity/            Identity development seeder and Resend adapter
│   │   └── Program.cs           Service registration and request pipeline
│   ├── MDMS.Application/
│   │   └── Features/            Auth contracts and other feature scaffolds
│   ├── MDMS.Domain/             Domain entities, enums, and common types
│   ├── MDMS.Infrastructure/
│   │   ├── Identity/            Identity user model and auth service
│   │   └── Persistence/         DbContext, migrations, and persistence scaffolds
│   ├── MDMS.Tests/              Backend service and feature tests
│   ├── Tests/MDMS.Tests/        Historical API/controller tests (not in active solution)
│   ├── MDMS.sln
│   └── neon.ts
└── .agents/skills/              Installed Neon project guidance
```

- `Frontend/` is the React, TypeScript, and Vite application for consumers, zone admins, and enterprise users. Routes live in `Frontend/src/app/routes.tsx`. Keep feature-specific pages, components, services, and types under the corresponding directory in `Frontend/src/features/`.
- `Backend/MDMS.sln` targets .NET 10. `MDMS.API` owns HTTP endpoints and startup configuration. `MDMS.Application` holds feature contracts and use cases. `MDMS.Domain` holds domain models and rules. `MDMS.Infrastructure` implements persistence and Identity services.
- Keep all application code under `Backend/` or `Frontend/`. The repository root is for project-wide documentation and tooling; do not add a second solution, fixture database, source tree, or scripts there.
- Authentication and the migrated End-user and Zone Admin services use the ASP.NET Core API and PostgreSQL. Enterprise services use the API where integrated and retain JSON Server for features still in transition. The frontend auth service uses `VITE_API_BASE_URL` when set and defaults to `/api`, which Vite proxies to `https://localhost:7001`. The tracked mock fixture is `Frontend/db.json`, served by JSON Server on port 3000.

## Feature integration

### Backend baseline before the Profile Settings migration

The bullets in this subsection are a historical snapshot from before profile settings and later feature integrations; use the current behavior sections below for present-day implementation guidance.

- Implemented: .NET 10 solution, ASP.NET Core Identity, login and logout, current-user lookup, antiforgery tokens, Resend password recovery, development account seeding, and EF Core configuration for Neon PostgreSQL.
- Pending: end-user, zone, and enterprise APIs and their business entities, persistence, and migrations. The current EF Core model contains only Identity tables. The solution has no automated backend test project.
- Verification: all four projects built with zero warnings and zero errors using `dotnet build Backend/MDMS.sln --no-restore -m:1 -nr:false`. This review did not verify live Neon connectivity or Resend delivery.

| Section | Frontend entry points | Current data source |
| --- | --- | --- |
| Auth | `/login`, `/forgot-password`, `/reset-password/:token` | ASP.NET Core Identity through `/api/auth` |
| End-user | `/dashboard`, `/profile`, `/user/*` | ASP.NET Core via `/api/end-user/*` |
| Zone | `/zone/*` | ASP.NET Core zone APIs through `/api/zone/*` |
| Enterprise | `/enterprise/*` | ASP.NET Core for migrated services; JSON Server for features still in transition |

### Authentication, role access, and logout

- Public routes are `/login`, `/forgot-password`, and `/reset-password/:token`. Password recovery must remain reachable without a signed-in session.
- The application root `/` and unknown paths redirect to `/login`. All end-user, Zone Admin, and Enterprise Admin application routes are placed behind `Frontend/src/app/RequireAuth.tsx`.
- Route groups require the corresponding Identity role: end-user routes require `End-user`, `/zone/*` requires `Zone Admin`, and `/enterprise/*` requires `Enterprise Admin`. Do not rely on the client-side guard as an API security boundary; backend controllers must continue to enforce authorization independently.
- `RequireAuth` checks the cookie-backed session by calling `GET /api/auth/me` through the credentialed Axios client. It renders no page while checking. A 401 redirects to login, preserving the requested local path so successful sign-in can return the user to that destination. A signed-in user with the wrong role sees Access denied and a link to their own dashboard.
- If session verification fails because the API cannot be reached or returns a server error, redirect to login with a notice to check the backend. Do not render protected page content or a separate retry screen while the backend is unavailable.
- Login selects the initial dashboard from the roles returned by the API. If login was initiated by a protected-route redirect, return to that requested path instead; accept only local paths and do not allow external redirect targets.
- The Header's **Log out** action must call `POST /api/auth/logout`; navigating to `/login` alone does not end the Identity session. The API's `SignInManager.SignOutAsync()` expires the `MDMS.Auth` cookie. Treat an already-unauthenticated 401 as signed out, but display logout failures instead of silently navigating away.
- State-changing authentication calls must retain credentialed requests and the `X-XSRF-TOKEN` header. Fetch a fresh token with `GET /api/auth/csrf` for logout because the cached pre-login token may no longer match the authenticated principal. Clear the cached request token after logout.
- Login uses the API's `rememberMe` setting to determine whether the cookie persists beyond the browser session. Explicit logout must expire the cookie regardless of that setting.

### Zone Admin user management

- The Zone Admin **User management** screen at `/zone/users` lists consumer accounts assigned to the signed-in administrator's zone; it is not the staff/team directory. Its data comes from `GET /api/zone/consumers`, exposed to the frontend as the `zoneConsumers` resource in `Frontend/src/features/zone/services/zoneAdminService.ts`.
- The endpoint is authenticated and zone-scoped. `ZoneAdminService.GetConsumersAsync` resolves the administrator's zone, selects customer accounts with the matching `CustomerAccounts.ZoneId`, and joins each account to its Identity user. Do not build this screen by displaying `GET /api/zone/team` results or by listing meters directly.
- The consumer DTO contains the account user's ID, name, email, phone, active/inactive status, and meter count. The account is returned once even if it has multiple associated meters; the count is reported separately. Inactive customer accounts remain visible with an `Inactive` status.
- The screen provides name/email/phone search, active/inactive filtering, paging, counts for total users and active/inactive accounts, and a per-user meter count. Staff invitation controls, team roles, and staff access-suspension actions do not belong on this consumer list.
- Keep the existing `/api/zone/team` endpoints available for staff/team operations; they are separate from consumer-account listing. When changing the response shape, update `ZoneConsumerDto`, `IZoneAdminService`, `ZoneAdminService`, the controller, and the frontend `ZoneConsumer` type/service together.
- The zone-consumer query has a backend service test that verifies zone isolation, active/inactive status, phone data, and meter counts. Run the backend test project after changes to this behavior.

- The login page defines its own light/dark palette in `Frontend/src/features/auth/pages/Login.css`. The shared primary button uses `--accent` and `--accent-hover`; keep these values aligned with the page's palette. In dark mode the primary action uses the yellow accent (`#facc15`) and darker hover (`#eab308`).

### Development consumer seed and meter history

- `DevelopmentDataSeeder` generates 48 consumer fixture accounts across four development zones and assigns a deterministic meter to each consumer. Four consumers receive an additional meter. Each seeded meter has 365 days of usage ending on the current Asia/Kolkata date, with hourly samples for the latest seven days; the seed also updates the meter's latest-reading and usage fields.
- For hourly chart demos, add `--hourly-readings` to the Development seed command. This keeps the 365-day range and replaces daily samples for the latest 90 days with 24 hourly readings per day on three fixture meters.
- Reading IDs are deterministic by meter and timestamp, so reruns do not duplicate the year of readings. The seeder removes only its deterministic legacy sample readings and stale marked fixture readings for the seeded meters; it must preserve unrelated production or user-created records.
- Run the command only in the Development environment, from the repository root. It applies all pending EF Core migrations before seeding and writes credentials only to a new absolute CSV path outside the repository:

  ```bash
  dotnet run --project Backend/MDMS.API --launch-profile https -- \
    --seed-development-data \
    --credentials-csv /absolute/path/outside/repository/credentials.csv
  ```

- This command resets passwords for all 54 development fixture accounts (2 enterprise admins, 4 zone admins, and 48 consumers). It refuses to overwrite an existing credentials file. The CSV is sensitive: keep it private, do not inspect or print its contents, do not place it in the repository, and do not share it in logs or source control.
- The configured Development database was seeded on 2026-12-06. A read-only aggregate verification confirmed 20 seeded meters and exactly 365 daily readings for each. The CSV was generated outside the repository with owner-only file permissions.

- Inspect the feature's existing services and types before changing an endpoint. Verify filters, sorting, pagination, and error handling wherever the feature relies on them.
- Reuse shared layouts, components, and theme tokens where they fit. Check both light and dark themes when changing shared styles.
- Use `Frontend/src/services/backendApi.ts` for credentialed API requests. Auth calls are defined in `Frontend/src/features/auth/services/authService.ts`. The API exposes `GET /api/auth/csrf` and `GET /api/auth/me` and uses POST for login, logout, forgot password, and reset password. Preserve credentialed requests and the existing `X-XSRF-TOKEN` flow for state-changing auth calls.
- Reset links target `/reset-password/:token` with the email in the `email` query parameter. The token expires after one hour. Forgot-password returns a generic response and reset submission displays the API's missing-account error when it receives a 404.

The profile API reads the current account from the Identity cookie. Name and phone edits use the existing Identity user record. The email is displayed from the sign-in account. Apply the `EndUserProfilePreferences` migration before using the screen with an existing database.

## Local development and checks

- The production frontend is hosted on Vercel. `Frontend/vercel.json` rewrites `/api/*` to the ASP.NET Core backend on Render and serves the React entry point for client routes. Keep the Vercel frontend on the relative `/api` base URL for this setup.

| Directory | Task | Command |
| --- | --- | --- |
| `Frontend/` | Install locked dependencies | `npm ci` |
| `Frontend/` | Start Vite | `npm run dev` |
| `Frontend/` | Serve mock dashboard data in a separate terminal | `npm run server` |
| `Frontend/` | Lint and build | `npm run lint`, then `npm run build` |
| `Backend/` | Build the solution | `dotnet build MDMS.sln` |
| `Backend/` | Run backend tests | `dotnet test MDMS.Tests/MDMS.Tests.csproj` |
| `Backend/` | Start the HTTPS API with a configured database | `dotnet run --project MDMS.API --launch-profile https` |
| `Backend/` | Start the API using `Backend/.env` | `npm run backend` (Node.js 22 or later) |

Use `npm run seed:enterprise` and `npm run seed:end-user` from `Frontend/` when you need to regenerate demo fixtures. Review any resulting changes to the tracked `db.json` before committing.

The older API/controller test sources are retained under `Backend/Tests/MDMS.Tests/` for reference. They are not included in the active solution because several assertions rely on outdated seed and service behavior; use `Backend/MDMS.Tests/` for the maintained test suite.

With the EF Core CLI available and the development database configured, apply migrations from the repository root using:

```bash
dotnet ef database update \
  --project Backend/MDMS.Infrastructure \
  --startup-project Backend/MDMS.API \
  -- --environment Development
```

For browser login testing, the Development seeder accepts `Auth:DevelopmentUser:Email`, `Password`, `DisplayName`, and `Role` under the same configuration prefix. Store development account values in API User Secrets. Supported roles are `End-user`, `Zone Admin`, and `Enterprise Admin`.

For UI changes, run the frontend checks and exercise the affected route. The main dashboard routes are `/dashboard`, `/zone/dashboard`, and `/enterprise/dashboard`. For backend changes, build the solution and exercise the affected endpoint. For auth changes, check the browser flow against the HTTPS API because it depends on cookies and antiforgery headers.

For service integration changes, check the relevant build, start the app, and exercise the service end to end. Report the commands and outcomes, including any failed or unverified checks. For password recovery, verify the email arrives, the link opens the React reset page, and the account can sign in with the new password.

## Configuration and changes

- Configure PostgreSQL with `ConnectionStrings:DefaultConnection` or `DATABASE_URL`. Use .NET User Secrets or environment variables for credentials. Keep live connection strings, API keys, and passwords out of tracked configuration files, including `appsettings.Development.json`. See [Backend setup](Backend/README.md) for Resend and password reset configuration.
- EF Core migrations and the model snapshot live in `Backend/MDMS.Infrastructure/Persistence/Migrations/`. Keep them in sync with persistence model changes and verify migrations against a development database or Neon branch.
- When an API contract changes, update its frontend service and types together. Keep mock fixtures and their seed scripts aligned when changing a mock-backed data model.

## Project references

- [Phase 1 report](Frontend/PHASE_1_REPORT.md) covers the Group 4 frontend deliverables. If editing the report, keep it to one formal page with concise headings, a stack summary, sections for the delivered screens, and the requested grass-green palette. Omit the reporting date and keep the report scoped to Phase 1.
- [Frontend setup](Frontend/README.md) covers the original mock-data workflow. [Backend setup](Backend/README.md) covers Resend and reset link configuration.
