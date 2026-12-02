# Setup and Deployment

> How to build, run, test and deploy ShipmentERP. Date: 2 December 2026.

### Contents

1. [Prerequisites](#1-prerequisites)
2. [Run locally (5 minutes)](#2-run-locally)
3. [Configuration reference](#3-configuration-reference)
4. [Database and migrations](#4-database-and-migrations)
5. [Running the tests](#5-running-the-tests)
6. [Frontend](#6-frontend)
7. [Docker](#7-docker)
8. [CI with GitHub Actions](#8-ci-with-github-actions)
9. [Production deployment checklist](#9-production-deployment-checklist)
10. [Troubleshooting](#10-troubleshooting)

Everything described here is in the repository and works with the current code.

---

## 1. Prerequisites

| Tool | Version | Notes |
|---|---|---|
| .NET SDK | 8.0.x | projects target `net8.0` (`Directory.Build.props`); solution file is `.slnx`, which needs **SDK 8.0.4xx+ or Visual Studio 2022 17.13+** |
| SQL Server | 2019+ / LocalDB / Developer / Docker image | default connection uses the local default instance `Server=.` with Windows authentication |
| dotnet-ef | 8.0.11 | local tool, restored with `dotnet tool restore` |
| Node.js + Angular CLI | Node 20 LTS, Angular 17 | for the frontend (planned) |
| Postman or newman | latest | to run `docs/ShipmentERP.postman_collection.json` |

---

## 2. Run locally

```bash
git clone <repo-url> ShipmentERP
cd ShipmentERP
dotnet tool restore
dotnet restore ShipmentERP.slnx
dotnet build ShipmentERP.slnx
dotnet run --project src/ShipmentERP.API --launch-profile https
```

On the first start in **Development** the API automatically:

1. applies all EF Core migrations (creates the `ShipmentERP` database and all schemas),
2. creates the 10 roles and syncs their permission claims,
3. seeds the demo company, departments, employees, users, customers, vendors, drivers and approval policies (only if the database is empty).

Then open:

- Swagger UI: `https://localhost:7204/swagger` (HTTP: `http://localhost:5038/swagger`)
- Health check: `https://localhost:7204/health`

Log in with `POST /api/auth/login` using e.g. `omar.saeed@nileexpress.test` / `Passw0rd!`, click **Authorize** in Swagger and paste the `accessToken`. All demo users are listed in `API_Documentation.md` §2.

To reset the demo data: `dotnet ef database drop --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API` and start the API again.

---

## 3. Configuration reference

`src/ShipmentERP.API/appsettings.json` (+ `appsettings.Development.json`):

| Key | Default | Description |
|---|---|---|
| `ConnectionStrings:Default` | `Server=.;Database=ShipmentERP;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` | SQL Server connection |
| `Jwt:Issuer` | `ShipmentERP` | token issuer |
| `Jwt:Audience` | `ShipmentERP.Clients` | token audience |
| `Jwt:SigningKey` | empty in `appsettings.json`; dev key in `appsettings.Development.json` | **≥ 32 characters**, the API refuses to start otherwise. Never commit a production key |
| `Jwt:ExpiryMinutes` | `120` | token lifetime |
| `Cors:Origins` | `["http://localhost:4200"]` | allowed frontend origins |
| `Serilog:MinimumLevel` | Information (Debug in Development) | logging levels; add sinks (Seq, file) here |
| `Integrations:Email:Provider` | `Mock` | `Mock` writes e-mails to the log; `Smtp` sends them (`Host`, `Port`, `EnableSsl`, `FromAddress`; credentials via user-secrets) |
| `WorkSchedule:TimeZone` | `Africa/Cairo` | company time zone for the attendance working day |
| `WorkSchedule:ShiftStart` / `GraceMinutes` | `09:00` / `15` | a check-in after shift start + grace is recorded as late |

Override any key with environment variables using `__` as separator, e.g.

```bash
ConnectionStrings__Default="Server=sql;Database=ShipmentERP;User Id=sa;Password=...;TrustServerCertificate=True"
Jwt__SigningKey="<random 64+ char secret>"
ASPNETCORE_ENVIRONMENT=Production
```

For local secrets use user-secrets instead of editing files:

```bash
dotnet user-secrets init --project src/ShipmentERP.API
dotnet user-secrets set "Jwt:SigningKey" "<your-dev-key>" --project src/ShipmentERP.API
```

Other connection strings:

| SQL Server | Connection string |
|---|---|
| LocalDB | `Server=(localdb)\\MSSQLLocalDB;Database=ShipmentERP;Trusted_Connection=True;MultipleActiveResultSets=true` |
| SQL Express | `Server=.\\SQLEXPRESS;Database=ShipmentERP;Trusted_Connection=True;TrustServerCertificate=True` |
| Docker | `Server=localhost,1433;Database=ShipmentERP;User Id=sa;Password=<pwd>;TrustServerCertificate=True` |

---

## 4. Database and migrations

Migrations live in `src/ShipmentERP.Infrastructure/Persistence/Migrations` (`InitialCreate`, `AddProcurement`, `AddFinanceAndNotifications`, then the migration for warehouse, BI, HR and agreements). The migrations history table is `dbo.__EFMigrationsHistory`.

```bash
# add a migration after changing entities/configurations
dotnet ef migrations add AddWarehouseBiHrAgreements \
  --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API \
  --output-dir Persistence/Migrations

# apply manually (Development applies automatically on start)
dotnet ef database update --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API

# generate an idempotent SQL script for production / DBA review
dotnet ef migrations script --idempotent -o artifacts/migrate.sql \
  --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API
```

If a database created before the Warehouse module contains shipments whose `OriginWarehouseId` points to no warehouse (any GUID was accepted before), the new foreign key cannot be created. Clear those values first: `UPDATE ops.Shipments SET OriginWarehouseId = NULL WHERE OriginWarehouseId NOT IN (SELECT Id FROM wh.Warehouses)` – or recreate the development database with `dotnet ef database drop`.

The demo seed runs in steps (master data, warehouses, six months of history, contracts and attendance); each step checks for its own data, so an existing development database gets the new demo data on the next start.

Automatic migration + seeding runs **only in Development**. In Production, apply the idempotent script (or a migration bundle `dotnet ef migrations bundle`) as a deployment step before starting the new version.

---

## 5. Running the tests

```bash
dotnet test ShipmentERP.slnx                                  # all tests (integration tests need SQL Server, see below)
dotnet test tests/ShipmentERP.UnitTests                       # domain + application rules
dotnet test tests/ShipmentERP.ArchitectureTests               # layer rules
dotnet test tests/ShipmentERP.IntegrationTests                # full API + real database + outbox
dotnet test ShipmentERP.slnx --collect:"XPlat Code Coverage"  # with coverage
```

**Integration tests** start the real API in memory (`WebApplicationFactory<Program>`, Development environment) against a
throw-away database. The factory drops and recreates the database once per run, so migrations and the demo seed run exactly
like a fresh install. The database comes from the environment variable `SHIPMENTERP_TEST_CONNECTION`; without it the tests use
`Server=(localdb)\MSSQLLocalDB;Database=ShipmentERP_IntegrationTests;…`.

```bash
# PowerShell, against SQL Server in Docker instead of LocalDB
$env:SHIPMENTERP_TEST_CONNECTION="Server=localhost,1433;Database=ShipmentERP_IntegrationTests;User Id=sa;Password=ShipmentErp!2026;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet test tests/ShipmentERP.IntegrationTests
```

API collection (API must be running):

```bash
npm i -g newman
newman run docs/ShipmentERP.postman_collection.json --insecure
```

Results are summarised in `Testing_Report.md` §6.

---

## 6. Frontend

Angular 17 (standalone components, signals, lazy routes) with Chart.js, in `frontend/`.

```bash
cd frontend
npm install
npm start            # http://localhost:4200
npm run build        # production build → dist/shipment-erp/browser
```

`ng serve` / `npm start` use `proxy.conf.json` (set as `proxyConfig` in `angular.json`), which forwards `/api` and `/health` to the API at
`https://localhost:7204`, so start the API first (`dotnet run --project src/ShipmentERP.API --launch-profile https`). Because the
browser only talks to the dev server, no CORS setup is needed in development; `Cors:Origins` still allows
`http://localhost:4200` for direct calls.

Sign in with any demo user (password `Passw0rd!`); the login page has a drop-down with all ten roles. The sidebar shows only
the screens the user's permissions allow, route guards block the rest and the `*appCan` directive hides buttons – but the
API checks every permission again, so the UI is a convenience, not the security boundary.

Structure:

| Folder | Content |
|---|---|
| `core/` | `api-endpoints.ts`, `permissions.ts`, `app-routes.ts` (no string literals in components), models, auth service + interceptor + guard + directive, error interceptor, toast service |
| `shared/` | data table with paging, KPI card, status badge, Chart.js wrapper, BI filter bar, formatting helpers |
| `layout/` | shell (sidebar + header), navigation definition with the permission per item, home redirect |
| `features/` | `dashboards`, `sales`, `operations`, `warehouse`, `procurement`, `vendors`, `finance`, `hr`, `admin`, `login` |

---

## 7. Docker

Files in the repository: `Dockerfile` (API, repository root as build context), `frontend/Dockerfile` (Node build → nginx),
`frontend/nginx.conf` (SPA fallback + proxy of `/api` to the API container), `docker-compose.yml`, `.dockerignore`.

```bash
docker compose up --build
```

| Service | URL | Notes |
|---|---|---|
| `frontend` | http://localhost:8081 | nginx serves the Angular build and proxies `/api` → `api:8080` (same origin, no CORS) |
| `api` | http://localhost:8080/swagger | `ASPNETCORE_ENVIRONMENT=Development` → migrations + demo seed on start |
| `sqlserver` | localhost,1433 | SQL Server 2022, data in the `sqldata` volume; the API waits for its health check |

Secrets have demo defaults; override them with a `.env` file next to `docker-compose.yml` (not committed):

```
SA_PASSWORD=<strong password>
JWT_SIGNING_KEY=<at least 32 characters>
```

Reset the demo data: `docker compose down -v` (removes the volume), then `docker compose up`.

The API container listens on HTTP only; `UseHttpsRedirection` logs a warning that no HTTPS port is configured and leaves
requests alone. In production, terminate TLS at a reverse proxy or load balancer.

---

## 8. CI with GitHub Actions

`.github/workflows/ci.yml` runs on every push to `main`/`master` and on pull requests:

| Job | What it does |
|---|---|
| `backend` | restore, Release build, unit + architecture tests (`--filter FullyQualifiedName!~IntegrationTests`), uploads the `.trx` results |
| `integration` | starts a SQL Server 2022 **service container**, sets `SHIPMENTERP_TEST_CONNECTION`, runs the integration tests, uploads results |
| `frontend` | Node 20, `npm install`, `npm run build` (fails on template or type errors) |
| `docker` | builds both images after `backend` and `frontend` pass, so a broken Dockerfile fails the pipeline |

Test results are attached to each run as artifacts (`unit-test-results`, `integration-test-results`).

---

## 9. Production deployment checklist

| # | Item |
|---|---|
| 1 | `ASPNETCORE_ENVIRONMENT=Production` (disables Swagger, auto-migration and demo seed) |
| 2 | Strong `Jwt__SigningKey` from a secret store (Azure Key Vault / environment secret), rotated periodically |
| 3 | SQL login with least privilege for the app (no `sa`); migrations run by the pipeline with a separate login |
| 4 | Apply the idempotent migration script before starting the new version |
| 5 | Create the first admin user through a one-time script; remove/disable demo users |
| 6 | HTTPS with a real certificate; HSTS; `Cors:Origins` = the real frontend URL only |
| 7 | Serilog sink to Seq / Application Insights; alerts on 5xx rate and on unprocessed outbox messages older than 5 minutes |
| 8 | Health check `/health` wired to the load balancer / container orchestrator |
| 9 | Database backups (full daily + log every 15 min) and a tested restore |
| 10 | When running more than one API instance: switch outbox delivery to row-claiming or a broker (see `ERP_Architecture.md` §10) |

Hosting options: Azure App Service + Azure SQL (simplest), or containers on Azure Container Apps / any Docker host with SQL Server.

---

## 10. Troubleshooting

| Problem | Cause / fix |
|---|---|
| `Configuration value 'Jwt:SigningKey' must be at least 32 characters.` on start | key missing in the current environment; set it in `appsettings.Development.json`, user-secrets or `Jwt__SigningKey` |
| `Connection string 'Default' is not configured` | add `ConnectionStrings:Default` |
| `A network-related or instance-specific error…` | SQL Server not running or wrong instance name; try the LocalDB connection string |
| `The SSL connection could not be established` from Postman/newman | dev certificate not trusted: `dotnet dev-certs https --trust`, or use the HTTP URL / `--insecure` |
| `.slnx` cannot be opened | update Visual Studio / .NET SDK, or build the projects directly: `dotnet build src/ShipmentERP.API` |
| Approval approved but no sales order appears | the outbox runs every 2 s; wait and refresh. If it still does not appear, check `outbox.OutboxMessages.Error` and the log |
| 403 on an endpoint | the logged-in role lacks the permission; see the matrix in `ERP_Architecture.md` §6.3 |
| 422 `Shipment.NoWarehouse` on dispatch | send the `warehouseId` of an existing warehouse in the dispatch body |
| `npm start` shows `ECONNREFUSED` / 504 for `/api` | the API is not running on `https://localhost:7204`; start it with the `https` launch profile or change `proxy.conf.json` |
| Integration tests fail with a connection error | LocalDB is not installed: set `SHIPMENTERP_TEST_CONNECTION` to another SQL Server (see §5) |
| `docker compose up` – API exits right after start | SQL Server took longer than the health check; run `docker compose up` again (data is kept in the volume) |
