# Setup and Deployment

> How to build, run, test and deploy ShipmentERP. Date: 1 December 2026.

### Contents

1. [Prerequisites](#1-prerequisites)
2. [Run locally (5 minutes)](#2-run-locally)
3. [Configuration reference](#3-configuration-reference)
4. [Database and migrations](#4-database-and-migrations)
5. [Running the tests](#5-running-the-tests)
6. [Frontend (planned)](#6-frontend-planned)
7. [Docker](#7-docker)
8. [CI with GitHub Actions](#8-ci-with-github-actions)
9. [Production deployment checklist](#9-production-deployment-checklist)
10. [Troubleshooting](#10-troubleshooting)

Items marked **Planned** are not in the repository yet; the rest works with the current code.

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

Migrations live in `src/ShipmentERP.Infrastructure/Persistence/Migrations` (current: `20261130213630_InitialCreate`). The migrations history table is `dbo.__EFMigrationsHistory`.

```bash
# add a migration after changing entities/configurations
dotnet ef migrations add AddProcurement \
  --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API \
  --output-dir Persistence/Migrations

# apply manually (Development applies automatically on start)
dotnet ef database update --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API

# generate an idempotent SQL script for production / DBA review
dotnet ef migrations script --idempotent -o artifacts/migrate.sql \
  --project src/ShipmentERP.Infrastructure --startup-project src/ShipmentERP.API
```

Automatic migration + seeding runs **only in Development**. In Production, apply the idempotent script (or a migration bundle `dotnet ef migrations bundle`) as a deployment step before starting the new version.

---

## 5. Running the tests

```bash
dotnet test ShipmentERP.slnx                                  # all tests
dotnet test tests/ShipmentERP.UnitTests                       # domain + permissions
dotnet test tests/ShipmentERP.ArchitectureTests               # layer rules
dotnet test ShipmentERP.slnx --collect:"XPlat Code Coverage"  # with coverage
```

API collection (API must be running):

```bash
npm i -g newman
newman run docs/ShipmentERP.postman_collection.json --insecure
```

Integration tests (planned) will use a separate database `ShipmentERP_Tests_*` on LocalDB, or a SQL Server Testcontainer in CI. Results go into `Testing_Report.md` §6.

---

## 6. Frontend (planned)

```bash
cd frontend
npm install
ng serve            # http://localhost:4200, API base URL in src/environments/environment.ts
```

Planned structure: `Dashboard`, `Sales`, `Operations`, `Warehouse`, `Procurement`, `Finance`, `HR`, `Vendors`, `Administration` feature modules; an HTTP interceptor adds the JWT; route guards and `*hasPermission` directive hide what the user cannot use (the API still enforces every permission).

---

## 7. Docker

**Planned files** – to be added to the repository root.

`src/ShipmentERP.API/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/ShipmentERP.API/ShipmentERP.API.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ShipmentERP.API.dll"]
```

`docker-compose.yml`:

```yaml
services:
  sql:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: "${SA_PASSWORD}"
    ports: ["1433:1433"]
    volumes: ["sqldata:/var/opt/mssql"]

  api:
    build: { context: ., dockerfile: src/ShipmentERP.API/Dockerfile }
    depends_on: [sql]
    environment:
      ASPNETCORE_ENVIRONMENT: Development        # Development = auto-migrate + seed for the demo
      ConnectionStrings__Default: "Server=sql,1433;Database=ShipmentERP;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=True"
      Jwt__SigningKey: "${JWT_SIGNING_KEY}"
    ports: ["8080:8080"]

  seq:
    image: datalust/seq:latest
    environment: { ACCEPT_EULA: "Y" }
    ports: ["5341:80"]

volumes:
  sqldata:
```

Run with a `.env` file (not committed) containing `SA_PASSWORD` and `JWT_SIGNING_KEY`, then `docker compose up --build` → Swagger at `http://localhost:8080/swagger`. Note: in Development the app uses HTTPS redirection; behind the container use `http://` or configure a certificate.

---

## 8. CI with GitHub Actions

**Planned** `.github/workflows/ci.yml`:

```yaml
name: ci
on: [push, pull_request]
jobs:
  build-test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: 8.0.x }
      - run: dotnet restore ShipmentERP.slnx
      - run: dotnet build ShipmentERP.slnx -c Release --no-restore
      - run: dotnet test ShipmentERP.slnx -c Release --no-build --logger trx --collect:"XPlat Code Coverage"
      - uses: actions/upload-artifact@v4
        if: always()
        with: { name: test-results, path: "**/TestResults/**" }
```

Integration tests will add a `services: mssql` container to this job.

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
| 422 `Shipment.NoWarehouse` on dispatch | send a `warehouseId` in the dispatch body (any GUID until the Warehouse module exists) |
