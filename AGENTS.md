# MDMS repository guide

MDMS is the Meter Data Management System built by Group 4. Phase 1 delivered the React frontend and seeded demo workflows. Backend integration started with authentication. The React app remains the UI as dashboard features move to the ASP.NET Core API.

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
│   │   ├── Identity/            Development seeder and Resend adapter
│   │   └── Program.cs           Service registration and request pipeline
│   ├── MDMS.Application/
│   │   └── Features/            Auth contracts and other feature scaffolds
│   ├── MDMS.Domain/             Domain entities, enums, and common types
│   ├── MDMS.Infrastructure/
│   │   ├── Identity/            Identity user model and auth service
│   │   └── Persistence/         DbContext, migrations, and persistence scaffolds
│   ├── MDMS.sln
│   └── neon.ts
└── .agents/skills/              Installed Neon project guidance
```

- `Frontend/` is the React, TypeScript, and Vite application for consumers, zone admins, and enterprise users. Routes live in `Frontend/src/app/routes.tsx`. Keep feature-specific pages, components, services, and types under the corresponding directory in `Frontend/src/features/`.
- `Backend/MDMS.sln` targets .NET 10. `MDMS.API` owns HTTP endpoints and startup configuration. `MDMS.Application` holds feature contracts and use cases. `MDMS.Domain` holds domain models and rules. `MDMS.Infrastructure` implements persistence and Identity services.
- Authentication uses the ASP.NET Core API and PostgreSQL. The frontend auth service uses `VITE_API_BASE_URL` when set and defaults to `/api`, which Vite proxies to `https://localhost:7001`. Dashboard features still use the JSON Server fixtures in `Frontend/db.json` through `Frontend/src/services/http.ts` on port 3000.

## Feature integration

### Backend baseline before the Profile Settings migration

- Implemented: .NET 10 solution, ASP.NET Core Identity, login and logout, current-user lookup, antiforgery tokens, Resend password recovery, development account seeding, and EF Core configuration for Neon PostgreSQL.
- Pending: end-user, zone, and enterprise APIs and their business entities, persistence, and migrations. The current EF Core model contains only Identity tables. The solution has no automated backend test project.
- Verification: all four projects built with zero warnings and zero errors using `dotnet build Backend/MDMS.sln --no-restore -m:1 -nr:false`. This review did not verify live Neon connectivity or Resend delivery.

| Section | Frontend entry points | Current data source |
| --- | --- | --- |
| Auth | `/login`, `/forgot-password`, `/reset-password/:token` | ASP.NET Core Identity through `/api/auth` |
| End-user | `/profile` | ASP.NET Core via `/api/end-user/profile` for personal details and notification preferences |
| End-user | `/dashboard`, `/user/*` | JSON Server |
| Zone | `/zone/*` | JSON Server |
| Enterprise | `/enterprise/*` | JSON Server |

- Inspect the feature's existing services and types before changing an endpoint. Verify filters, sorting, pagination, and error handling wherever the feature relies on them.
- Reuse shared layouts, components, and theme tokens where they fit. Check both light and dark themes when changing shared styles.
- Use `Frontend/src/services/backendApi.ts` for credentialed API requests. Auth calls are defined in `Frontend/src/features/auth/services/authService.ts`. The API exposes `GET /api/auth/csrf` and `GET /api/auth/me` and uses POST for login, logout, forgot password, and reset password. Preserve credentialed requests and the existing `X-XSRF-TOKEN` flow for state-changing auth calls.
- Reset links target `/reset-password/:token` with the email in the `email` query parameter. The token expires after one hour. Forgot-password returns a generic response and reset submission displays the API's missing-account error when it receives a 404.

The profile API reads the current account from the Identity cookie. Name and phone edits use the existing Identity user record. The email is displayed from the sign-in account. Apply the `EndUserProfilePreferences` migration before using the screen with an existing database.

## Local development and checks

| Directory | Task | Command |
| --- | --- | --- |
| `Frontend/` | Install locked dependencies | `npm ci` |
| `Frontend/` | Start Vite | `npm run dev` |
| `Frontend/` | Serve mock dashboard data in a separate terminal | `npm run server` |
| `Frontend/` | Lint and build | `npm run lint`, then `npm run build` |
| `Backend/` | Build the solution | `dotnet build MDMS.sln` |
| `Backend/` | Start the HTTPS API with a configured database | `dotnet run --project MDMS.API --launch-profile https` |
| `Backend/` | Start the API with Neon environment loading | `npm ci`, then `npm run backend` |

Use `npm run seed:enterprise` and `npm run seed:end-user` from `Frontend/` when you need to regenerate demo fixtures. Review any resulting changes to the tracked `db.json` before committing.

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
