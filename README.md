# MDMS

MDMS is a React and ASP.NET Core Meter Data Management System. The React app serves End-user, Zone Admin, and Enterprise Admin experiences; the backend provides authenticated HTTP APIs backed by PostgreSQL. Features still transitioning to the API use the frontend's local JSON Server fixtures.

## Repository layout

- [`Backend/`](./Backend/) — ASP.NET Core API, application/domain/infrastructure projects, EF Core persistence, and backend tests.
- [`Frontend/`](./Frontend/) — React, TypeScript, and Vite application, feature screens, demo fixtures, and fixture-generation scripts.
- [`AGENTS.md`](./AGENTS.md) — repository-wide architecture, implementation, and workflow guidance.
- [`Backend/README.md`](./Backend/README.md) — detailed backend setup, database, migrations, APIs, and development data guidance.
- [`Frontend/README.md`](./Frontend/README.md) — detailed frontend setup, routes, data sources, and commands.

The root is intentionally kept for repository-wide documentation and tooling. Application code and runtime data belong under `Backend/` or `Frontend/`.

## Quick start

### Backend

Configure PostgreSQL and any required development account or email settings as described in the [Backend setup guide](./Backend/README.md). From the repository root, run:

```bash
dotnet run --project Backend/MDMS.API --launch-profile https
```

### Frontend

In another terminal:

```bash
cd Frontend
npm ci
npm run dev
```

The Vite development server proxies `/api` requests to the local HTTPS backend by default. Start the mock server separately only when exercising features that still use JSON fixtures:

```bash
cd Frontend
npm run server
```

See the [Frontend guide](./Frontend/README.md) for seed scripts, environment configuration, and validation commands.
