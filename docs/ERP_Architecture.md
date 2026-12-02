# ShipmentERP Architecture

> Part 6 of Task 9 – technical architecture of the prototype.
> Date: 1 December 2026.

This document explains how ShipmentERP is structured and why. Statements about the code refer to the repository as of this date; all back-end modules are implemented (status updated 2 December 2026); the few remaining items are marked **Planned**.

### Coverage of the Part 6 requirements

| Requirement from the task | Section |
|---|---|
| Clean Architecture solution structure | [2](#2-solution-structure-clean-architecture) |
| Modular monolith vs microservices, with justification | [1](#1-architecture-decision-modular-monolith) |
| Module boundaries | [3](#3-module-boundaries) |
| Database ownership and relationships | [4](#4-database-ownership-and-relationships) |
| Cross-module communication and business event handling | [5](#5-cross-module-communication-and-business-events) |
| Authentication and authorization | [6](#6-authentication-and-authorization) |
| External API integration | [7](#7-external-api-integration-adapters) |
| Error handling and logging | [8](#8-error-handling-and-logging) |
| Transaction management | [9](#9-transaction-management) |
| Scalability considerations | [10](#10-scalability-considerations) |
| Architecture decision records (trade-offs) | [11](#11-architecture-decision-records) |
| Part 11: multiple branches/companies, scaling to production | [12](#12-part-11-questions) |

---

## 1. Architecture decision: modular monolith

**Decision:** one deployable ASP.NET Core application with strongly separated business modules, one SQL Server database with **one schema per module**, and in-process asynchronous events through a transactional outbox.

| Criterion | Modular monolith | Microservices | Weight for this project |
|---|---|---|---|
| Consistency between departments (core ERP need) | Local ACID transactions + outbox | Sagas, eventual consistency everywhere | High |
| Development speed for one developer | One solution, one debug session | Many repos/pipelines, service discovery | High |
| Reporting across modules (BI) | SQL views across schemas in one DB | Data must be replicated to a warehouse first | High |
| Operational cost | One app + one DB (+ optional Seq) | Kubernetes, broker, distributed tracing | High |
| Independent scaling of modules | Limited (scale the whole app) | Per service | Low at prototype scale |
| Team autonomy | Module folders + architecture tests | Full | Low (single team) |
| Path to extraction later | Schemas + events already separate | – | Medium |

**Justification:** ERP value comes from *shared data and consistent processes*. A modular monolith keeps those cheap (local transactions, joins for reports) while the module boundaries, schema-per-module and event-based communication keep the option to extract a module (for example Tracking or Notifications) into a service if it ever needs independent scaling. Most commercial ERPs studied in Part 2 (Odoo, ERPNext, Dynamics 365 F&O) are also modular systems over one database.

---

## 2. Solution structure (Clean Architecture)

```
ShipmentERP/
├── Directory.Build.props        net8.0, nullable, implicit usings for every project
├── Directory.Packages.props     central NuGet versions
├── ShipmentERP.slnx
├── src/
│   ├── ShipmentERP.Domain/            no dependencies on any framework
│   │   ├── Common/        Entity, AuditableEntity, Guard, BusinessRuleException, IDomainEvent
│   │   ├── Organization/  Company, Department, JobPosition, Employee, Driver, AttendanceRecord, AttendancePolicy
│   │   ├── Customers/     Customer, CustomerContact, CustomerContract, CustomerInteraction
│   │   ├── Sales/         ShipmentRequest, Quotation, QuotationLine, SalesOrder
│   │   ├── Shipments/     Shipment, ShipmentTracking, ShipmentAssignment, ShipmentLifecycle, ShipmentMetrics
│   │   ├── Vendors/       Vendor, VendorContract, VendorServiceRate
│   │   ├── Procurement/   PurchaseRequest, VendorQuotation, PurchaseOrder, VendorEvaluation
│   │   ├── Finance/       CustomerInvoice, VendorInvoice, Payment, Expense, ShipmentProfitability
│   │   ├── Warehousing/   Warehouse, InventoryItem, InventoryMovement
│   │   ├── Notifications/ Notification
│   │   ├── Approvals/     ApprovalPolicy, ApprovalRequest, ApprovalHistory
│   │   ├── Administration/AuditLog
│   │   ├── Enums/  Events/  ValueObjects/ (Address, Cargo)
│   ├── ShipmentERP.Application/       use cases (CQRS with MediatR)
│   │   ├── Common/        IApplicationDbContext, ICurrentUser, Permissions, Roles, ValidationBehavior, exceptions
│   │   ├── Auth/ Customers/ Sales/ Shipments/ Vendors/ Approvals/ Organization/ Attendance/ Administration/
│   │   ├── Procurement/ Finance/ Warehousing/ Notifications/
│   │   └── Reporting/     dashboards, drill-down, export builders (read-only)
│   ├── ShipmentERP.Infrastructure/    EF Core, Identity, JWT, outbox, numbering, seed
│   │   ├── Persistence/   AppDbContext, Configurations/, Interceptors/, Outbox/, Migrations/, Seed/
│   │   ├── Identity/      ApplicationUser, ApplicationRole, IdentityService, JwtOptions
│   │   ├── Services/      DocumentNumberGenerator (SQL sequences), WorkSchedule (time zone, shift rule)
│   │   ├── Integrations/  LoggingEmailSender, SmtpEmailSender, MockCarrierGateway
│   │   ├── Notifications/ NotificationDispatchWorker (background sender)
│   │   └── Reporting/     ExcelReportExporter (ClosedXML), PdfReportExporter (QuestPDF)
│   └── ShipmentERP.API/               thin HTTP layer
│       ├── Controllers/   one type per file, only map HTTP → command/query
│       ├── Events/        request bodies (partial nested records of the controllers)
│       ├── Middleware/    GlobalExceptionHandler + one IProblemDetailsMapper per exception type (RFC 7807)
│       ├── Infrastructure/AuthenticationSetup, CurrentUser
│       └── (planned) Hubs/ (SignalR live tracking)
├── tests/
│   ├── ShipmentERP.UnitTests/         domain rules of every module + permissions + report tables
│   ├── ShipmentERP.ArchitectureTests/ layer rules with NetArchTest
│   └── ShipmentERP.IntegrationTests/  WebApplicationFactory + real SQL Server: end-to-end workflow, ERP-11/14/15
├── frontend/                          Angular 17 app (see 2.1)
├── Dockerfile, docker-compose.yml     API image; SQL Server + API + frontend stack
└── .github/workflows/ci.yml           build, unit/architecture/integration tests, frontend build, Docker images
```

### 2.1 Frontend structure (Angular 17)

```
frontend/src/app/
├── core/
│   ├── api-endpoints.ts   ApiEndpoints, ApiActions, DashboardKinds, ReportFormats – every URL piece in one place
│   ├── permissions.ts     the same permission names the API puts in the JWT
│   ├── app-routes.ts      AppRoutes + link(...) – route paths, never typed inline
│   ├── models/            DTO interfaces, enum constants (+ status tone), dashboard filter
│   ├── auth/              AuthService (signals, session in localStorage), auth interceptor, permissionGuard, *appCan directive
│   └── http/              ApiService (get/post/put/download), error interceptor (problem details → toast, 401 → logout)
├── shared/                DataTable, KpiCard, StatusBadge, Chart (Chart.js), FilterBar (the six BI filters), formatting
├── layout/                Shell (sidebar + header + toasts), Navigation (each item carries its permission), homeRedirect
└── features/              dashboards · sales · operations · warehouse · procurement · vendors · finance · hr · admin · login
```

- **Standalone components + lazy routes:** each screen is loaded only when opened; every route declares the permission it
  needs (`permissionGuard` reads `data.permissions`).
- **Signals** hold screen state; no store library is needed at this size.
- **Authorization in the UI is cosmetic:** the sidebar, guards and `*appCan` hide what a role cannot use, but the API checks the
  same permission on every request (Implementation rule "Do not rely on frontend authorization alone").
- **No business rules in the UI:** for example, the shipment screen shows only the status buttons in `allowedNextStatuses`,
  which the API computes from the domain `ShipmentLifecycle`; dashboards render the aggregated DTOs and never sum transactions.
- **Deployment:** `npm run build` produces static files; in Docker nginx serves them and proxies `/api` to the API container
  (one origin, no CORS).

Dependency direction (checked by `LayerDependencyTests`):

```mermaid
flowchart TB
    API[ShipmentERP.API] --> APP[ShipmentERP.Application]
    API --> INF[ShipmentERP.Infrastructure]
    INF --> APP
    APP --> DOM[ShipmentERP.Domain]
    INF --> DOM
```

| Rule | Enforced by test |
|---|---|
| Domain depends on no other layer or framework (no EF Core, no ASP.NET) | `Domain_does_not_depend_on_other_layers_or_frameworks` |
| Application does not depend on Infrastructure or API | `Application_does_not_depend_on_infrastructure_or_api` |
| Infrastructure does not depend on API | `Infrastructure_does_not_depend_on_api` |
| Controllers never touch persistence directly ("no workflows in controllers") | `Controllers_do_not_touch_persistence_directly` |
| Domain entities have no public setters (state changes only through methods that check rules) | `Domain_entities_have_no_public_setters` |

---

## 3. Module boundaries

| Module | Owns (entities) | Public surface used by others | SQL schema | Status |
|---|---|---|---|---|
| Organization & HR | Company, Department, JobPosition, Employee, Driver, AttendanceRecord | IDs; driver availability | `org` | Implemented |
| CRM | Customer, CustomerContact, CustomerContract, CustomerInteraction | Customer ID, primary contact | `crm` | Implemented |
| Sales | ShipmentRequest, Quotation, QuotationLine, SalesOrder | `SalesOrderCreated`, `QuotationApproved`; order read model | `sales` | Implemented |
| Operations | Shipment, ShipmentTracking, ShipmentAssignment | shipment events (`ShipmentCreated` … `ShipmentDelivered`) | `ops` | Implemented |
| Vendors | Vendor, VendorContract, VendorServiceRate | approved carriers, `EnsureCanReceiveOrders()`, `ICarrierContractRates` | `vendor` | Implemented |
| Approvals | ApprovalPolicy, ApprovalRequest, ApprovalHistory | `IApprovalWorkflow.StartAsync`, approval events | `approval` | Implemented |
| Administration | AuditLog, users/roles (Identity) | audit query | `audit`, `identity` | Implemented |
| Warehouse | Warehouse, InventoryItem, InventoryMovement | availability query, `IWarehouseDirectory` (port owned by Operations) | `wh` | Implemented |
| Procurement | PurchaseRequest, VendorQuotation, PurchaseOrder, VendorEvaluation | `PurchaseOrderApproved`, `ICarrierPurchaseVerifier` (port owned by Operations) | `proc` | Implemented |
| Finance | CustomerInvoice, VendorInvoice, Payment, Expense | invoice/payment events, `IShipmentProfitabilityCalculator` | `fin` | Implemented |
| Notifications | Notification | – (consumer only) | `ntf` | Implemented |
| Reporting / BI | no own data; aggregate queries over the other schemas | dashboard queries, exports | – | Implemented |

Boundary rules:

1. A module writes **only** to its own schema.
2. Cross-module **writes** happen only through events (or the explicit `IApprovalWorkflow` service).
3. Cross-module **reads** for a use case are allowed through the shared `IApplicationDbContext` (pragmatic choice for a prototype), but only by ID and read-only. Reporting reads through views.
4. Approvals is generic: it knows a `DocumentType`, `DocumentId`, `DocumentNumber` and `Amount`, not what a quotation or PO is. New approvable documents need no change in the Approvals module.

---

## 4. Database ownership and relationships

- One SQL Server database `ShipmentERP`, one schema per module (`Schemas.cs`): `org`, `crm`, `sales`, `ops`, `vendor`, `approval`, `audit`, `outbox`, `identity`, `numbering`.
- Primary keys are `Guid` generated in the domain (entities exist with an ID before saving, so events can carry it). `AuditLog` uses a `bigint` identity key because it is append-only and high volume.
- Foreign keys across modules use `DeleteBehavior.Restrict`; business records are deactivated, not deleted.
- Value objects (`Address`, `Cargo`) are EF Core owned types stored as columns on the owning table (`OriginCity`, `DestinationCity`, `CargoWeightKg` …).
- Document numbers (`SH-2026-000001`) come from SQL Server `SEQUENCE`s in the `numbering` schema, so numbers are unique and gap-tolerant under concurrency.

Full ERD, keys, indexes and constraints: `Database_ERD.md`.

---

## 5. Cross-module communication and business events

### 5.1 Mechanism

1. A command handler loads aggregates, calls domain methods. The entity checks its rules and calls `Raise(new SomethingHappened(...))`.
2. The handler calls `SaveChangesAsync` **once**.
3. `AuditAndOutboxInterceptor` (EF Core `SaveChangesInterceptor`) runs inside that save and:
   - stamps `CreatedAtUtc/CreatedBy/UpdatedAtUtc/UpdatedBy`,
   - adds one `AuditLog` row per changed entity,
   - serialises each raised domain event into an `OutboxMessage`.
   Everything is committed in the **same transaction**.
4. `OutboxProcessor` (hosted `BackgroundService`) polls every 2 seconds, takes up to 20 unprocessed messages in `OccurredOnUtc` order, and publishes each as `DomainEventNotification<TEvent>` through MediatR **in a new DI scope**.
5. Handlers in other modules react, change their own aggregates and save — which can raise further events (chain: `ApprovalRequestApproved` → `QuotationApproved` → `SalesOrderCreated`).

### 5.2 Delivery guarantees

| Property | How |
|---|---|
| No lost events | event stored in the same transaction as the change |
| No phantom events | rolled-back change → no outbox row |
| At-least-once delivery | message marked processed only after handlers succeed; up to 5 attempts, error text stored |
| Idempotent handlers | handlers check current state first (e.g. quotation must still be `PendingApproval`); unique indexes as a second guard |
| Isolation of failures | each message gets its own scope/DbContext |

### 5.3 Why not RabbitMQ in the prototype?

All modules run in one process, so an in-process publisher over the outbox gives the same guarantees without operating a broker. The outbox design is broker-ready: replacing `PublishAsync` with a RabbitMQ/Azure Service Bus publisher is a change in one Infrastructure class (see ADR-04).

---

## 6. Authentication and authorization

### 6.1 Authentication

- ASP.NET Core Identity (`AddIdentityCore`) with EF Core stores in the `identity` schema. Password ≥ 8 chars, unique e-mail, lockout after 5 failed attempts for 15 minutes.
- `POST /api/auth/login` returns a signed **JWT** (HMAC-SHA256, 120 minutes, issuer/audience validated, 30 s clock skew). Signing key must be ≥ 32 chars; the app refuses to start otherwise. In development it comes from `appsettings.Development.json` / user secrets, in production from an environment variable or Key Vault.
- Token claims: user id, e-mail, full name, **department id**, roles, and **permission** claims.
- Every user is linked to an `Employee` and a `Department` (`ApplicationUser.EmployeeId`, `DepartmentId`) – no duplicated person data.

### 6.2 Authorization

- **Permission-based, not role-based.** Endpoints require a permission policy, e.g. `[Authorize(Policy = Permissions.ShipmentsWrite)]`. One policy is registered per permission.
- Roles are only bundles of permissions stored as **role claims** in the database; `DbInitializer.SyncRolesAsync` keeps them in sync with `Permissions.ByRole` on start-up.
- **Fallback policy = authenticated user**: an endpoint without an attribute is still protected. Only `login` and `/health` are anonymous.
- **Department-based access**: approval requests carry `RequiredRole` and an optional `ApproverDepartmentId`; `DecideApproval` refuses a user who lacks the role or belongs to another department, and refuses the requester (no self-approval).
- Authorization is enforced on the server for every endpoint; the frontend only hides buttons (Implementation Rule "do not rely on frontend authorization alone").

### 6.3 Permission matrix (seeded defaults)

| Permission | Admin | GM | Sales Mgr | Sales Agent | Ops Mgr | Ops Agent | WH Clerk | Proc. | Finance | HR |
|---|---|---|---|---|---|---|---|---|---|---|
| customers.read | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | | | ✓ | |
| customers.write | ✓ | | ✓ | ✓ | | | | | | |
| sales.read | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | | | ✓ | |
| sales.write | ✓ | | ✓ | ✓ | | | | | | |
| approvals.read | ✓ | ✓ | ✓ | | ✓ | | | | | |
| approvals.decide | ✓ | ✓ | ✓ | | ✓ | | | | | |
| approvals.policies.manage | ✓ | | | | | | | | | |
| shipments.read | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | |
| shipments.write | ✓ | | | | ✓ | ✓ | | | | |
| warehouse.read | ✓ | ✓ | | | ✓ | ✓ | ✓ | | | |
| warehouse.write | ✓ | | | | ✓ | | ✓ | | | |
| procurement.read | ✓ | ✓ | | | ✓ | | | ✓ | | |
| procurement.write | ✓ | | | | | | | ✓ | | |
| vendors.read | ✓ | ✓ | | | ✓ | ✓ | | ✓ | ✓ | |
| vendors.write | ✓ | | | | | | | ✓ | | |
| vendors.approve | ✓ | ✓ | | | | | | | | |
| finance.read | ✓ | ✓ | | | | | | | ✓ | |
| finance.write | ✓ | | | | | | | | ✓ | |
| hr.read | ✓ | ✓ | | | ✓ | ✓ | | | | ✓ |
| hr.write | ✓ | | | | | | | | | ✓ |
| dashboard.executive | ✓ | ✓ | | | | | | | | |
| reports.read | ✓ | ✓ | ✓ | | ✓ | | | | ✓ | |
| audit.read | ✓ | ✓ | | | | | | | | |
| admin.users | ✓ | | | | | | | | | |

Note: the Finance Officer approves vendor invoices by policy, but `approvals.decide` is not in the seeded Finance bundle yet; it must be added when the Finance module is built.

---

## 7. External API integration (adapters)

Rule: *do not integrate third-party APIs directly into business logic.* Every provider sits behind an interface in **Application**; implementations live in **Infrastructure/ExternalIntegrations** and are selected by configuration.

| Port (Application interface) | Mock adapter (prototype) | Real adapter (production) | Status |
|---|---|---|---|
| `IEmailSender` | `LoggingEmailSender` – writes the message to the log (the `Notification` row is the record) | `SmtpEmailSender` (included, `Integrations:Email:Provider = Smtp`) or SendGrid | **Implemented** (mock + SMTP) |
| `ICarrierGateway` (rate quotes) | `MockCarrierGateway` – deterministic prices per carrier and route | carrier REST API (e.g. Aramex/DHL) | **Simulated** (booking/tracking planned) |
| `IReportExporter` | – | `ExcelReportExporter` (ClosedXML), `PdfReportExporter` (QuestPDF) | **Implemented** |
| `IPaymentGateway` (optional) | sandbox mock returning success/failure | Paymob / Stripe sandbox | Planned (payments are recorded manually) |

What changes for a real integration: only the adapter class, its options (base URL, API key from secrets) and an `HttpClient` registration with a resilience policy (timeout, retry with back-off, circuit breaker). Business handlers and workflows do not change (ERP-15).

---

## 8. Error handling and logging

- **Validation:** FluentValidation validators run in a MediatR `ValidationBehavior` before every command → **400** `ValidationProblemDetails` with errors per field.
- **Business rules:** domain throws `BusinessRuleException(ShipmentErrors.InvalidTransition(from, to))` → **422** with `code` (e.g. `Shipment.InvalidTransition`). Every `Error` (code + message) is defined once in the aggregate's `*Errors` class; codes are built from type and member names, never typed by hand.
- **Mapping is open/closed:** `GlobalExceptionHandler` asks the registered `IProblemDetailsMapper`s (one per exception type). Supporting a new exception type means adding a mapper, not editing the handler.
- **Not found** → 404, **authentication failed** → 401, **forbidden** (e.g. wrong department for an approval) → 403.
- **Unexpected** → 500 with a generic message; details only in the log.
- All responses are RFC 7807 problem details and include `traceId`, which is also written to `AuditLog.TraceId`, so a user-reported error can be matched to the log and to the data change.
- **Logging:** Serilog, request logging middleware, enriched from log context. Business rejections (4xx) are logged at Information, 5xx at Error. Seq sink can be added through configuration only.

---

## 9. Transaction management

- **One command = one `SaveChangesAsync` = one database transaction.** Business rows, audit rows and outbox rows commit together.
- Cross-module processes are **not** one big transaction; they are chains of local transactions connected by outbox events (eventual consistency in seconds). This is the standard ERP-like trade-off: each step is atomic, the whole process is traceable through statuses.
- **Concurrency:** unique and filtered unique indexes protect the critical invariants (one sales order per quotation, one pending approval per document, one active assignment per shipment, one active PO per request, one active invoice per shipment / per PO, one attendance record per employee and day). Stock lines (`InventoryItems`) carry a `rowversion`: a concurrent stock change loses with **409 Conflict** (`ConcurrencyConflictMapper`). Row versions on Shipment, Quotation and invoices are planned for the UI phase.
- Read queries use `AsNoTracking`.

---

## 10. Scalability considerations

| Concern | Prototype | Production path |
|---|---|---|
| API throughput | stateless API (JWT) | run N instances behind a load balancer |
| Outbox processing with several instances | single poller | `UPDLOCK, READPAST` row claiming or move to a broker |
| Large lists | server-side paging (`PagedResult`) and filtering | keyset paging for audit/tracking |
| Reporting load | SQL views + indexes on status/date | read replica or nightly fact tables; cache dashboard KPIs |
| Tracking updates from many drivers | REST | SignalR hub + separate Tracking service if volume grows |
| Audit log growth | single table, indexed by entity and time | partition by month, archive |
| Multi-tenancy | one company | `CompanyId`/`BranchId` on documents + global query filter (section 12) |

---

## 11. Architecture decision records

| ADR | Decision | Alternatives | Trade-off accepted |
|---|---|---|---|
| ADR-01 | Modular monolith | Microservices | Cannot scale modules independently |
| ADR-02 | One DB, schema per module | DB per module | Discipline needed to avoid cross-schema writes; gains joins for BI |
| ADR-03 | Domain events + transactional outbox | Direct calls between modules; publish after commit | Eventual consistency (seconds); extra table and poller |
| ADR-04 | In-process publisher over the outbox | RabbitMQ from day one | No broker to operate; must switch when scaling out |
| ADR-05 | Permission claims, roles as bundles | `[Authorize(Roles=…)]` | Slightly bigger tokens; access changes need no code |
| ADR-06 | Approval policies as data | Hard-coded `if amount > X` | Need a policy admin screen |
| ADR-07 | Audit via EF interceptor | Manual audit calls; SQL temporal tables | Only changes made through EF are audited |
| ADR-08 | GUID keys created in the domain | identity ints | Larger indexes; events and links can be built before save |
| ADR-09 | BI over SQL views, not a separate warehouse | ETL to a star schema | Fine at prototype volume; revisit for big data |
| ADR-10 | Odoo as the functional reference model | SAP, ERPNext | See `ERP_Products_Comparison_Matrix.md` §3 |

---

## 12. Part 11 questions

**How would the system support multiple branches or companies?**
`Company` already exists and owns departments. The extension is: add `CompanyId` (and `BranchId`) to every business document, put it in the JWT, and apply an EF Core **global query filter** so every query is scoped automatically; numbering sequences per company; approval policies per company/branch; BI filters by branch. Inter-company shipments become a sales order in one company and a purchase order in the other.

**How would you scale this prototype into a production ERP?**
1. Build the Angular UI. 2. Add `rowversion` concurrency on the remaining aggregates and refresh tokens. 3. Move outbox delivery to a broker and run several API instances. 4. Read replica for BI, then fact tables if volume requires. 5. Real provider adapters with resilience policies and secrets in Key Vault. 6. CI/CD with automated migrations, health checks, monitoring (Seq/Application Insights). 7. Extract a module into a service only when a measured need appears (likely Tracking/Notifications).

---

## 13. Coding standards (enforced in code review and tests)

| Rule | How it is applied |
|---|---|
| **No magic strings or numbers** | Error codes and messages live in `*Errors` classes (`Error.For<Shipment>(nameof(NotAssigned), …)`). Field names and lengths live in `*Fields` classes (`TextField`) and `FieldLengths`, used by the domain `Guard`, the EF Core configuration **and** the FluentValidation rules. Table, constraint and route names are constants (`Tables`, `ConstraintNames`, `ApiRoutes`); check-constraint SQL is built by `Sql` from `nameof` and domain constants. |
| **Single responsibility** | One handler class per command, query or event; one file per use case (`Module/Commands/AssignShipment.cs` = command + validator + handler). Shared loading logic sits behind small interfaces (`IShipmentRepository`, `IDriverAvailability`, `IApproverAuthorization`). Test: `Every_handler_class_handles_exactly_one_request_or_event`. |
| **Open/closed** | New approvable documents need only a policy row; new exception types need only a new `IProblemDetailsMapper`; new downstream reactions need only a new event handler. |
| **Liskov / interface segregation** | Interfaces are small and role-specific (one loader per aggregate, one authorization check) instead of a generic repository. |
| **Dependency inversion** | Handlers depend on abstractions (`IApplicationDbContext`, `IDocumentNumberGenerator`, `TimeProvider`, `ICurrentUser`); the clock is injected everywhere, the domain never reads the system clock. |
| **Encapsulation (OOP)** | Entities expose no public setters (test: `Domain_entities_have_no_public_setters`); state changes only through methods that check business rules. |
