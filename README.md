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

## Phase 3 local Compose stack

The five services are React Web, ASP.NET Core API, .NET Worker, PostgreSQL and RabbitMQ. Web proxies the same-origin `/api` requests to the API. The API and Worker share the PostgreSQL database and RabbitMQ exchange. The usual deployed API can still use Neon through `ConnectionStrings__DefaultConnection` or `DATABASE_URL`. Compose uses a local database for the demo.

From the repository root, set local credentials in the shell and start the stack:

```bash
export MDMS_POSTGRES_PASSWORD="$(openssl rand -hex 24)"
export MDMS_RABBIT_PASSWORD="$(openssl rand -hex 24)"
docker compose up --build
```

Open `http://localhost:8080`. The web port binds to loopback. The API migrates the local PostgreSQL database before it becomes healthy. Keep the same passwords for later starts with the same volumes. To stop the stack and keep data, run `docker compose stop` from the same shell.

The API uses a fixed rate of INR 5 per kWh and a 200 kWh threshold by default. To change them, set `MDMS_FIXED_TARIFF` and `MDMS_HIGH_CONSUMPTION_THRESHOLD` before starting Compose. These settings apply to new bills and alerts. Legacy account-level bills are preserved and block re-billing that account for the same period.

### Demo data and workflow

On the dedicated local stack, run the Development fixture seeder after startup. It resets the development fixture account passwords. Choose a fresh CSV path inside the container, copy it to an owner-only directory outside the repository, and keep it private.

```bash
demo_dir="$(mktemp -d /tmp/mdms-phase3-demo.XXXXXX)"
docker compose exec api dotnet MDMS.API.dll --seed-development-data --credentials-csv /tmp/mdms-phase3-accounts.csv
docker compose cp api:/tmp/mdms-phase3-accounts.csv "$demo_dir/accounts.csv"
chmod 600 "$demo_dir/accounts.csv"
```

1. As Enterprise Admin, use **Generate monthly bills** on the dashboard. Select an unbilled period with at least two readings per meter. Fresh fixtures leave the current month unbilled. Generating the same period again skips meters already billed. The threshold is evaluated as part of generation. For a short period, use a lower threshold on the demo stack to produce an alert.
2. As a consumer in an active zone, open a generated bill and select the simulated **Failure** outcome. Confirm payment, check that the bill is unpaid, and find the failed transaction in payment history. Repeat with **Success** to mark it paid. **High consumption alerts** shows the meter, measured consumption, threshold, period, and status.
3. As Zone Admin or Enterprise Admin, open **Bulk meter commands**, select two or more meters, and submit **Ping meter** or **Request latest reading**. Click **Refresh** to see the request summary and each meter's stored result. Zone Admin selection and request access are restricted to their assigned zone. The Worker uses simulated ping and persisted meter readings.
4. Use `docker compose ps` to check the five services and `docker compose logs worker` to see processing results. PostgreSQL is the source of truth for request state. The Worker acknowledges messages after saving results and checks for a terminal result before reprocessing a redelivery.

For queued execution outside Compose, configure the same PostgreSQL connection and `RabbitMq__Uri` in the API and Worker. When the API has no broker configured, it completes simulated pings and stored-reading lookups directly and saves the per-meter results. Both modes require the Phase 3 migration. Use a direct connection when applying it on Neon.
