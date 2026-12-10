# MDMS Backend

The Backend uses PostgreSQL through EF Core and Npgsql. The React application must call the Backend API; it must never connect to PostgreSQL directly.

## Run the backend locally

1. Install the .NET 10 SDK and obtain access to the team's Neon development database. Follow [Configure the shared Neon development database](#configure-the-shared-neon-development-database) below.
2. Use a development database with the current schema. If migrations are pending, follow [Apply migrations](#apply-migrations).
3. Start the HTTPS API from the repository root.

   ```bash
   dotnet run --project Backend/MDMS.API --launch-profile https
   ```

4. Confirm the API responds at `https://localhost:7001/api/auth/csrf`. If the local HTTPS certificate is untrusted, run `dotnet dev-certs https --trust` on your development machine.
5. Start React using the [Frontend guide](../Frontend/README.md) and sign in with an existing development account. For browser checks, use the role that matches the feature you are testing. Configure [password reset email](#password-reset-email) when testing email delivery.

For direct API calls, retain the cookies returned by the server. Fetch `GET /api/auth/csrf` and send the returned `requestToken` as `X-XSRF-TOKEN` with `POST /api/auth/login`. After signing in, fetch a fresh token for authenticated writes and logout. Use `GET /api/auth/me` to check the signed-in account and roles.

## Configure the shared Neon development database

1. Request access to the team's Neon project and use its shared development branch/database (or an isolated development branch when requested).
2. Copy the connection string from the authorized Neon project. Store it in local .NET User Secrets for the API project; do not put it in `appsettings*.json`, source control, frontend environment variables, or chat messages:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<NEON_CONNECTION_STRING>" --project Backend\MDMS.API
   ```

3. Keep each developer's credentials private. Do not use production credentials or real customer data for development.

## Apply migrations

Coordinate schema changes with the team. Review and commit EF Core migration files with the code change, and make sure only one person applies a migration to the shared branch at a time:

The existing Neon development database contains End-user tables and migration-history entries that are not all represented in this checkout. `EnterpriseDataModel` is designed for that existing schema and must not be applied to a clean database or any target until its metadata has been checked and the generated SQL explicitly reviewed. Do not run the update or seed commands until the team has approved the database change.

```powershell
dotnet ef database update --project Backend\MDMS.Infrastructure --startup-project Backend\MDMS.API
```

The seed command below applies pending migrations automatically, so it has the same preflight and approval requirements as the update command.

## Seed development data

Only run this against the authorized development database after the team has approved any pending migrations. The command requires the API environment to be `Development` and applies pending migrations. It creates 2 enterprise admins, 4 zone admins, and 48 end users with reserved `.invalid` email addresses, with 12 end users per zone. Four consumers have a second seeded meter. Every seeded meter has distinct usage across 365 consecutive local dates, including hourly samples for the latest seven days. Each consumer has bills for the previous 12 completed calendar months. Re-running refreshes that rolling year of readings and the seeded meter's latest-reading values, removes only obsolete reading fixtures and legacy second meters for these deterministic development consumers, and refreshes the seeded alerts' meter references; it does not delete unrelated rows. Each run generates new passwords for all fixture accounts and writes them to a CSV outside the repository; protect that file and do not commit it.

```powershell
dotnet run --project Backend/MDMS.API --launch-profile https -- --seed-development-data --credentials-csv "<absolute-csv-path-outside-repository>"
```

The data seed is repeatable. Re-running it rotates passwords for the deterministic fixture accounts, so use the CSV from the latest run. If a deterministic demo identity already exists with conflicting profile or role data, the seeder fails explicitly rather than changing that account. Do not run development seeding against production.

## Environment variables and deployment

For dotenv-based local development, put `DATABASE_URL` and any Resend settings in the Git-ignored `Backend/.env`. Run `npm run backend` from `Backend/` with Node.js 22 or later to load that file and start the HTTPS API.

To use a locally running RabbitMQ broker for bulk meter commands, set `RabbitMq__Uri` in `Backend/.env` to the broker's AMQP connection URI on port 5672. Run `npm run worker` from `Backend/` in a second terminal. Both processes load the same database and broker settings. The queue appears as `mdms.meter-commands.worker` in RabbitMQ Management.

### Hosted bulk meter commands on Render

1. Provision a RabbitMQ broker reachable by Render that supports durable quorum queues. Keep its connection URI in Render's secret environment settings.
2. Deploy a Docker background worker from the same revision as the API. Set the Docker build context to `Backend` and select `Backend/MDMS.Worker/Dockerfile` when paths are relative to the repository root. Give the worker the same PostgreSQL connection setting as the API and set `RabbitMq__Uri` to the hosted broker URI.
3. In RabbitMQ Management, check that `mdms.meter-commands.worker` has a consumer. Then add the same `RabbitMq__Uri` to the API and redeploy it.
4. Submit a bulk command from the hosted frontend. Verify publish and acknowledgement activity in RabbitMQ and the per-meter result in MDMS.

When running `dotnet run` directly, configure `ConnectionStrings:DefaultConnection` in User Secrets or supply `ConnectionStrings__DefaultConnection` or `DATABASE_URL` in the process environment. For deployments, use the hosting platform's environment variables and secrets. Set `Cors__AllowedOrigins__0` to override the first allowed frontend origin.

The production defaults currently allow the Vercel frontend at `https://mdms-tawny.vercel.app` and send reset links to its `/reset-password` route. Update `MDMS.API/appsettings.Production.json` if the frontend domain changes; deployment environment variables can override these values.

## Run backend tests

The active solution includes the maintained service test project. Run it from `Backend/`:

```bash
dotnet test MDMS.sln
```

The older API/controller test sources under `Tests/MDMS.Tests/` are retained for reference but are not part of the active solution. Their assumptions about current seed and service behavior are outdated; do not treat them as the maintained test suite.

## Enterprise zones API

The Enterprise zone list and detail APIs are available at:

```text
GET /api/zones?page=1&pageSize=25&search=zone&status=Active&sortBy=ZoneCode&sortOrder=asc
GET /api/zones/{zone-guid}
POST /api/zones
PUT /api/zones/{zone-guid}
PATCH /api/zones/{zone-guid}/status
GET /api/zones/{zone-guid}/summary
GET /api/zones/{zone-guid}/meters?page=1&pageSize=25&status=Active&sortBy=MeterNo&sortOrder=asc
GET /api/zones/{zone-guid}/users?page=1&pageSize=25&status=Active&sortBy=UserCode&sortOrder=asc
GET /api/meters?page=1&pageSize=25&zoneId={zone-guid}&status=Active&sortBy=MeterNo&sortOrder=asc
POST /api/meters
PUT /api/meters/{meter-guid}
PATCH /api/meters/{meter-guid}/status
GET /api/users?page=1&pageSize=25&zoneId={zone-guid}&category=Admins&status=Active&sortBy=UserCode&sortOrder=asc
PATCH /api/users/{user-guid}/status
PATCH /api/users/{user-guid}/role
GET /api/analytics/dashboard
GET /api/analytics/zone-averages
GET /api/analytics/zone-comparison?period=Month
GET /api/analytics/user-status-by-year
GET /api/alerts?page=1&pageSize=25&zoneId={zone-guid}&severity=Critical&status=Open&sortBy=CreatedAt&sortOrder=desc
PATCH /api/alerts/{alert-guid}/status
GET /api/audit-logs?page=1&pageSize=25&user=Zone%20Admin&status=Success&from=2025-12-01T00:00:00Z&to=2025-12-31T23:59:59Z&sortBy=Timestamp&sortOrder=desc
GET /api/settings
PUT /api/settings
```

Zone creation, edits, and status changes; meter creation/edits/status changes; user status and role changes; alert acknowledgement/resolution; and Settings updates require an authenticated `Enterprise Admin` session and the antiforgery request token from `GET /api/auth/csrf`. User role changes accept `Consumer` and `Zone Admin` only; Enterprise Admin accounts and users with other or multiple roles are protected. A Consumer who owns meters cannot be promoted, and a Zone Admin must be unassigned from their zone before becoming a Consumer. Successful role changes are recorded in the audit log. Zone writes validate that the selected user is an active, unassigned `Zone Admin`; status changes are recorded in the audit log. Meter creation requires a unique meter ID, an active zone, and an active Consumer assigned to that zone. Meter edits are limited to address and tariff; owner, zone, installation date, and readings are immutable through this workflow. New meters start Active. Meter status writes support `Active` and `Deactivated`; `Pending` meters cannot be activated or deactivated through this action. Alerts can transition from Open to Acknowledged or Resolved, and from Acknowledged to Resolved. Resolved alerts cannot be reopened through this endpoint; invalid transitions return 409.

List responses use `{ "items": [...], "total": 4 }`. Page size is bounded to 100. The global meter and user endpoints accept an optional `zoneId`; the user endpoint accepts `category=All`, `Admins`, or `Consumers`. Zone list sorting supports `ZoneCode`, `Name`, `AdminName`, `TotalMeters`, and `Status`; meter sorting supports `MeterNo`, `OwnerName`, `Status`, and `LastReading`; user sorting supports `UserCode`, `Name`, `Email`, `Role`, `ZoneName`, `Status`, and `CreatedOn`. Invalid query values return a validation response, and an unknown zone returns 404.

Analytics uses persisted consumption in `BillDays`; zone comparisons accept `Week`, `Month`, or `Year` and are anchored to the latest available consumption date. Zones without recorded consumption return zero values. User status history is grouped by account creation year using each account's current active status.

The alerts endpoint supports zone, severity, status, search, pagination, and allow-listed sorting. Use `status=Unresolved` to include open and acknowledged alerts while excluding resolved alerts.

The audit-log endpoint supports user, status, date-range, search, pagination, and allow-listed sorting. It returns the audit log's saved actor display name, so historical entries remain readable if the user account is later removed.

Settings updates validate retention ranges and supported localisation values. `PUT /api/settings` requires an authenticated `Enterprise Admin` session and the antiforgery request token from `GET /api/auth/csrf`.

To exercise this locally, configure an `Enterprise Admin` development identity in API User Secrets (`Auth:DevelopmentUser:Email`, `Password`, `DisplayName`, and `Role`). Keep those values private and set `Role` to `Enterprise Admin`; never commit credentials.

## Password reset email

Password reset emails are sent through the Resend API. Create a Resend API key and verify a sender domain in Resend before using a sender address from that domain.

From the `Backend` directory, store the API key in .NET User Secrets rather than in `appsettings.json`:

```bash
read -rsp "Resend API key: " RESEND_API_KEY; echo
dotnet user-secrets set "Email:Resend:ApiKey" "$RESEND_API_KEY" --project MDMS.API/MDMS.API.csproj
unset RESEND_API_KEY
dotnet user-secrets set "Email:Resend:From" "MDMS <no-reply@your-verified-domain.com>" --project MDMS.API/MDMS.API.csproj
```

Replace the example sender with an address on your verified domain. In deployments, provide `Email__Resend__ApiKey`, `Email__Resend__From`, and `Auth__PasswordReset__ResetPageUrl` through the hosting platform's secret and environment-variable settings. The reset page URL must point to the public frontend's `/reset-password` route.

The reset link is valid for one hour. The frontend reads its token from `/reset-password/{token}` and the email address from the `email` query parameter.

## End-user API

The authenticated end-user API is under `/api/end-user` and requires the `End-user` role. It serves customer-owned data only; callers cannot select another user or customer in query parameters.

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/end-user/dashboard` | Account summary and billing/payment totals |
| `GET` | `/api/end-user/consumption?range=Day` | Current and previous period buckets (`Day`, `Week`, `Month`, or `Year`) |
| `GET` | `/api/end-user/meter-readings` | Date-filtered, newest-first paginated readings |
| `GET` | `/api/end-user/bills` | Paginated bills with optional `status` and `search` filters |
| `GET` | `/api/end-user/bills/{billId}` | A bill owned by the current account |
| `GET` | `/api/end-user/bills/{billId}/readings` | Daily readings and charges for a bill |
| `POST` | `/api/end-user/bills/{billId}/payments` | Pay an owned unpaid bill using the mock gateway |
| `GET` | `/api/end-user/payments` | Paginated payment history |
| `GET` | `/api/end-user/notifications` | Paginated notifications; supports `unreadOnly=true` |
| `PUT` | `/api/end-user/notifications/{notificationId}/read` | Mark one owned notification as read |
| `POST` | `/api/end-user/notifications/read-all` | Mark all current-account notifications as read |

All successful API `GET` responses outside `/api/auth` are cached in process memory for 15 minutes. Cache entries vary by the full query string and, for authenticated requests, the signed-in Identity user ID and roles; anonymous responses use a separate cache partition. Authentication, current-user, and antiforgery endpoints are excluded. Successful API mutations evict the API cache tag for that process. This cache is not shared between API instances and is cleared when an instance restarts; Redis is not required.

The profile routes remain under `/api/end-user/profile`. End-user data is linked through one active `CustomerAccount` per Identity account; each account stores its IANA time-zone ID (default `Asia/Kolkata`) so date filters and consumption buckets follow the customer’s local day. Apply migrations before starting the API:

```bash
dotnet ef database update \
  --project Backend/MDMS.Infrastructure \
  --startup-project Backend/MDMS.API \
  -- --environment Development
```

In Development, configuring `Auth:DevelopmentUser` with the `End-user` role creates a demo account with a meter, readings, bills, a successful sample payment, and notifications. The seeder only creates this sample once for an account; it does not overwrite existing customer data.

The bill detail screen supports UPI, Card, and Net banking through a mock payment gateway; it does not charge real accounts. End-user bill reads reflect overdue status and the late fee after the due date, including bills generated before they became overdue. A failed gateway result is recorded as a failed attempt and can be retried. A successful result marks the bill paid, records a receipt/transaction ID, creates an in-app notification and audit entry, and prevents a second successful payment for that bill. Payment requests require the existing `X-XSRF-TOKEN` antiforgery header. The database enforces one successful payment per bill with the `BillPaymentProtection` migration.

Enterprise Admins can generate bills for a chosen month with `POST /api/billing/monthly` and `{ "month": "yyyy-MM" }`. Generation uses each active account's meter readings in its local time zone, creates daily charge details, sends an in-app bill notification, and skips accounts that already have a bill for that month. The progressive tariff is Rs 3.50/unit for the first 100 units, Rs 4.80/unit for the next 100, and Rs 6.00/unit above 200; it adds a Rs 50 fixed monthly charge, 5% tax on energy plus fixed charges, and a Rs 25 late fee after the due date. Bills are due on the 12th of the following month. This endpoint requires an authenticated `Enterprise Admin` session and the antiforgery token.

`BillPaymentProtection` adds a filtered unique index that prevents duplicate successful payments. Coordinate and review pending migration SQL before applying schema changes to the shared Neon development database; never apply it to production without approval.

The payment gateway is intentionally a mock/test implementation. Replace it with a real provider adapter and verify its server-side payment result before enabling real-money payments.

## Zone admin API

The authenticated zone-admin API is under `/api/zone` and requires the `Zone Admin` Identity role. It resolves the zone from the signed-in account or its active zone-team membership; clients cannot choose another zone's ID. The React zone screens use this API instead of JSON Server.

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/zone/profile` | Zone profile and service areas |
| `GET` | `/api/zone/dashboard` | Meter, reading, and billing summary |
| `GET` | `/api/zone/meters` | Zone meter inventory |
| `GET` | `/api/zone/meters/{meterId}` | Meter details |
| `POST` | `/api/zone/meters` | Register a meter in the signed-in zone |
| `POST` | `/api/zone/meters/{meterId}/sync` | Persist a sync request for the meter |
| `POST` | `/api/zone/meters/{meterId}/service-requests` | Open a service request for the meter |
| `GET` | `/api/zone/meter-readings?meterId={id}` | Recent readings, optionally for one meter |
| `GET` | `/api/zone/team` | Zone team |
| `POST` | `/api/zone/team` | Create an invited Identity account and email its password-setup link |
| `PATCH` | `/api/zone/team/{memberId}/status` | Activate or suspend a team member |
| `GET` | `/api/zone/alerts` | Zone alerts |
| `PATCH` | `/api/zone/alerts/{alertId}/status` | Acknowledge or resolve an alert |
| `GET` | `/api/zone/reports/consumption?period=Month` | Week, month, or year consumption comparison |
| `GET` | `/api/zone/reports/area-usage` | Usage grouped by configured service area |
| `GET` | `/api/zone/reports/library` | Available report exports |
| `GET` | `/api/zone/settings/defaults` | Default operational settings |
| `PUT` | `/api/zone/settings` | Save operational settings |
| `GET` | `/api/zone/tariff-plans` | Tariff choices for meter registration |

State-changing requests require the existing `X-XSRF-TOKEN` antiforgery header and credentialed cookie. Team invitations use the configured Resend sender and `Auth:PasswordReset:ResetPageUrl`; an invitation is not created if email delivery fails. Suspending a member disables the Identity account. A zone administrator cannot suspend their own account.

The migration `ZoneAdminData` adds zone ownership/settings, alerts, team membership, service areas, and zone fields to the existing `Meters`/`MeterReadings` model. Meters already linked to customer accounts remain linked; zone registrations can also exist without an end-user account until that association is established. Apply the migration using the database-update command above before starting the API.

In Development, configuring `Auth:DevelopmentUser:Role` as `Zone Admin` provisions a Mangalore North demo zone, sample meters/readings/alerts, and a linked admin team record. Production zones and meter telemetry must be provisioned by trusted business workflows. Sync requests are persisted for downstream processing; this API does not communicate with physical meters or ingest device telemetry.

### Phase 2 rollout

Apply the `Phase2ZoneCoordinatesAndUserStatus` migration to the existing database before deploying the updated Render API. Verify the migration on a development branch first. The Vercel frontend continues to use the relative `/api` base URL and its Render rewrite.

Zone customer onboarding and Enterprise zone-admin onboarding use the same Resend configuration as password recovery. Configure a verified sender on Render for delivery to customer addresses. If delivery fails after account creation, the app reports the failure and the user can use password recovery once email is available.

For a development-only hourly chart demo, add `--hourly-readings` to the existing seed command. It extends hourly coverage from seven to 90 days for three fixture meters while preserving their aggregate consumption and the 365-day coverage. The seed command resets fixture passwords and writes a new private credentials CSV.
