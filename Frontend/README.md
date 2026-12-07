# MDMS Frontend

The frontend is a React, TypeScript, and Vite application for End-user, Zone Admin, and Enterprise Admin workflows. It owns the user interface and calls the ASP.NET Core API over HTTP; browser code must never connect directly to PostgreSQL.

## Local setup

Install the locked dependencies from this directory:

```bash
npm ci
```

Configure and start the API by following the [Backend setup guide](../Backend/README.md). Then start Vite:

```bash
npm run dev
```

Vite loads the Git-ignored `Frontend/.env`. Set `VITE_API_BASE_URL=/api` to use the local Vite proxy to `https://localhost:7001`. For a different API origin, set its full URL including `/api`. Keep database credentials and email-provider keys in backend configuration.

## Routes and access

- Public authentication routes: `/login`, `/forgot-password`, and `/reset-password/:token`.
- End-user application: `/dashboard`, `/profile`, and `/user/*`; access requires the `End-user` role.
- Zone Admin application: `/zone/*`; access requires the `Zone Admin` role.
- Enterprise Admin application: `/enterprise/*`; access requires the `Enterprise Admin` role.
- `/` and unknown paths redirect to `/login`. Protected routes verify the cookie-backed session through `GET /api/auth/me`; authorization must also be enforced by backend endpoints.

The login flow can return a user to a protected local path after sign-in. Password recovery remains public and uses the API email/reset flow. Logout must call the backend so the Identity cookie is expired; navigation alone is not a logout.

## API and mock data

- Authentication uses the ASP.NET Core API under `/api/auth`.
- End-user services use `/api/end-user` for account profile, dashboard/consumption, meter readings, bills/payments, and notifications.
- Zone Admin services use the authenticated, zone-scoped `/api/zone` endpoints.
- Enterprise feature services use backend endpoints for migrated zones, meters, users, analytics, alerts, audit logs, and settings. Features that have not migrated remain backed by the local JSON Server fixture.
- The fixture is [`db.json`](./db.json). From this directory, start the mock server in a separate terminal with:

  ```bash
  npm run server
  ```

- Regenerate demo data with `npm run seed:enterprise` or `npm run seed:end-user`. These scripts update the tracked fixture; review its diff before keeping changes.

## Project structure

- `src/app/` — route definitions and session/role guards.
- `src/features/auth/` — login and password recovery.
- `src/features/end-user/`, `src/features/zone/`, and `src/features/enterprise/` — role-specific pages, services, and types.
- `src/services/` — shared API and mock-data HTTP clients.
- `src/shared/` — layouts, common components, theme, and context.
- `scripts/` — demo fixture generators.
- `public/` — static assets.

## Validation

Run these commands from `Frontend/`:

```bash
npm run lint
npm run build
```

For browser verification, keep the backend running for API-backed routes and start JSON Server only when testing a feature that still uses fixtures.

### Enterprise zone map on Vercel

The Enterprise dashboard uses Leaflet with OpenStreetMap tiles. Add latitude and longitude to zones in Enterprise Zone management. The map reads zone data through the existing Vercel `/api` proxy and needs no map environment variables. Public tiles are subject to the [OpenStreetMap tile usage policy](https://operations.osmfoundation.org/policies/tiles/).
