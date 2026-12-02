# Database Design and ERD

> Part 7 of Task 9 – entity relationship design for ShipmentERP.
> Date: 1 December 2026. Source of truth for implemented tables: migration `20261130213630_InitialCreate`.

Tables marked **Implemented** exist in the current migration. Tables marked **Planned** are designed here and will be added with their module.

### Coverage of the Part 7 requirements

| Requirement from the task | Section |
|---|---|
| ERD covering the main entities | [2](#2-erd) |
| Minimum entity list (29 entities) – mapping and business purpose | [3](#3-entity-catalogue) |
| Primary and foreign keys | [4](#4-table-definitions-implemented), [5](#5-planned-tables) |
| Important indexes | [6](#6-important-indexes) |
| Status and life-cycle definitions | [7](#7-status-and-life-cycle-definitions) |
| Data integrity constraints | [8](#8-data-integrity-constraints) |
| Sample seed data | [9](#9-sample-seed-data) |
| Tables not in the task list, with business purpose | [3.2](#32-extra-tables-and-why-they-exist) |

---

## 1. Conventions

| Convention | Rule |
|---|---|
| Schemas | one per module: `org`, `crm`, `sales`, `ops`, `vendor`, `approval`, `audit`, `outbox`, `identity`, `numbering` (planned: `wh`, `proc`, `fin`, `ntf`, `bi`) |
| Primary keys | `Id uniqueidentifier`, generated in the domain. Exceptions: `AuditLogs.Id bigint identity`, Identity claim tables `int` |
| Foreign keys | `<Entity>Id`, `ON DELETE NO ACTION` (Restrict) across modules; child collections (lines, contacts, tracking) cascade from their parent |
| Money | `decimal(18,2)` with a `Currency nchar(3)` column on priced documents; rates `decimal(5,4)`; weights/volumes/quantities `decimal(12,3)` |
| Dates | `date` for business dates (pickup, delivery, hire), `datetime2` UTC for events (`…AtUtc`) |
| Enums | stored as `int` (values in section 7) |
| Audit columns | `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy` on every `AuditableEntity`, filled by the interceptor |
| Value objects | `Address` → `<Prefix>Line1/City/Country/PostalCode`; `Cargo` → `CargoDescription/WeightKg/VolumeCbm/Pieces` |
| Document numbers | SQL `SEQUENCE` per document type in `numbering`; format `PREFIX-YYYY-000001` |
| Deletion | business records are never hard-deleted; they are deactivated/cancelled |

---

## 2. ERD

### 2.1 Organization, security and master data

```mermaid
erDiagram
    Company ||--o{ Department : has
    Department ||--o{ JobPosition : defines
    Department ||--o{ Employee : employs
    JobPosition ||--o{ Employee : "held by"
    Employee |o--o| Driver : "internal driver"
    Vendor ||--o{ Driver : "external drivers"
    Employee |o--o| User : "login for"
    Department |o--o{ User : "scopes"
    User }o--o{ Role : UserRoles
    Role ||--o{ RoleClaim : "permissions"
    Customer ||--o{ CustomerContact : has
    Vendor ||--o{ VendorContract : "planned"
    VendorContract ||--o{ VendorServiceRate : "planned"
    Department |o--o{ ApprovalPolicy : "approver dept"

    Company {
      uuid Id PK
      string Name
      string TaxNumber }
    Department {
      uuid Id PK
      uuid CompanyId FK
      string Code UK
      string Name }
    Employee {
      uuid Id PK
      string EmployeeNumber UK
      string Email UK
      uuid DepartmentId FK
      uuid JobPositionId FK
      int Status }
    Driver {
      uuid Id PK
      int Type
      uuid EmployeeId FK "internal only"
      uuid CarrierVendorId FK "external only"
      string LicenseNumber UK
      bool IsAvailable }
    Customer {
      uuid Id PK
      string Code UK
      string Name
      decimal CreditLimit
      int PaymentTermsDays
      bool IsActive }
    Vendor {
      uuid Id PK
      string Code UK
      int Type
      int Status }
    User {
      uuid Id PK
      uuid EmployeeId FK
      uuid DepartmentId FK }
```

### 2.2 Order-to-cash and shipment flow

```mermaid
erDiagram
    Customer ||--o{ ShipmentRequest : sends
    CustomerContact |o--o{ ShipmentRequest : "requested by"
    ShipmentRequest ||--o{ Quotation : "quoted by"
    Quotation ||--|{ QuotationLine : contains
    Quotation ||--o| SalesOrder : "converted to"
    SalesOrder ||--o| Shipment : "fulfilled by"
    Customer ||--o{ Shipment : "for"
    Shipment ||--|{ ShipmentTracking : "history"
    Shipment ||--o{ ShipmentAssignment : "assignments"
    Driver ||--o{ ShipmentAssignment : assigned
    Vendor |o--o{ ShipmentAssignment : "carrier"
    Warehouse |o--o{ Shipment : "dispatched from"
    Shipment ||--o| CustomerInvoice : "invoiced (planned)"
    CustomerInvoice ||--o{ Payment : "paid by (planned)"

    ShipmentRequest {
      uuid Id PK
      string Number UK
      uuid CustomerId FK
      uuid CustomerContactId FK
      date RequestedPickupDate
      int Status }
    Quotation {
      uuid Id PK
      string Number UK
      uuid ShipmentRequestId FK
      uuid CustomerId FK
      decimal Subtotal
      decimal TaxAmount
      decimal Total
      int Status }
    SalesOrder {
      uuid Id PK
      string Number UK
      uuid QuotationId FK,UK
      uuid CustomerId FK
      decimal Total
      int Status }
    Shipment {
      uuid Id PK
      string Number UK
      uuid SalesOrderId FK
      uuid CustomerId FK
      date PlannedPickupDate
      date PlannedDeliveryDate
      datetime DeliveredAtUtc
      int Status
      bool RequiresExternalCarrier
      uuid OriginWarehouseId FK }
    ShipmentTracking {
      uuid Id PK
      uuid ShipmentId FK
      int Status
      string Location
      datetime OccurredAtUtc }
    ShipmentAssignment {
      uuid Id PK
      uuid ShipmentId FK
      uuid DriverId FK
      uuid CarrierVendorId FK
      bool IsActive }
```

### 2.3 Procure-to-pay, warehouse, finance (Planned) and cross-cutting tables

```mermaid
erDiagram
    Shipment ||--o{ PurchaseRequest : "needs carrier"
    PurchaseRequest ||--o{ VendorQuotation : "receives"
    Vendor ||--o{ VendorQuotation : submits
    VendorQuotation |o--o| PurchaseOrder : "selected as"
    Vendor ||--o{ PurchaseOrder : "supplies"
    Shipment ||--o{ PurchaseOrder : "for"
    PurchaseOrder ||--o{ VendorInvoice : "billed by"
    VendorInvoice ||--o{ Payment : "paid by"
    Shipment ||--o{ Expense : "costs"
    Warehouse ||--o{ InventoryItem : stores
    Customer ||--o{ InventoryItem : owns
    InventoryItem ||--o{ InventoryMovement : moves
    Shipment |o--o{ InventoryMovement : "dispatch/receipt"
    ApprovalPolicy |o--o{ ApprovalRequest : "chosen by"
    ApprovalRequest ||--|{ ApprovalHistory : "history"
    User ||--o{ Notification : receives
    AuditLog }o--|| User : "actor (by id)"

    PurchaseOrder {
      uuid Id PK
      string Number UK
      uuid VendorId FK
      uuid ShipmentId FK
      decimal Total
      int Status }
    VendorInvoice {
      uuid Id PK
      string Number UK
      uuid PurchaseOrderId FK
      decimal Total
      int Status }
    CustomerInvoice {
      uuid Id PK
      string Number UK
      uuid ShipmentId FK,UK
      uuid CustomerId FK
      decimal Total
      date DueDate
      int Status }
    Payment {
      uuid Id PK
      string Number UK
      int Direction
      decimal Amount }
    ApprovalRequest {
      uuid Id PK
      int DocumentType
      uuid DocumentId
      decimal Amount
      string RequiredRole
      int Status }
```

`ApprovalRequest.DocumentId` is a **polymorphic reference** (Quotation, PurchaseOrder or VendorInvoice, selected by `DocumentType`), so it has no physical foreign key. Integrity is kept by the Approvals module and the unique index `UX_ApprovalRequests_PendingPerDocument`.

---

## 3. Entity catalogue

### 3.1 The 29 entities required by the task

| Task entity | Table | Module | Business purpose | Status |
|---|---|---|---|---|
| Company | `org.Companies` | Organization | legal entity; root for multi-company | **Implemented** |
| Department | `org.Departments` | Organization | the 9 departments; approval scoping | **Implemented** |
| User | `identity.Users` | Security | login, linked to Employee + Department | **Implemented** |
| Role | `identity.Roles` | Security | bundle of permissions | **Implemented** |
| Permission | `identity.RoleClaims` (`ClaimType = 'permission'`) | Security | fine-grained access; stored as role claims instead of a separate table | **Implemented** |
| Employee | `org.Employees` | HR | staff master data | **Implemented** |
| Customer | `crm.Customers` | CRM | customer master data, credit limit, payment terms | **Implemented** |
| CustomerContact | `crm.CustomerContacts` | CRM | people at the customer; one primary | **Implemented** |
| Vendor | `vendor.Vendors` | Vendors | carriers, warehouse providers, suppliers | **Implemented** |
| VendorContract | `vendor.VendorContracts` | Vendors | agreed terms and validity | Planned |
| Warehouse | `wh.Warehouses` | Warehouse | storage locations, capacity | Planned (FK column exists on Shipment) |
| InventoryItem | `wh.InventoryItems` | Warehouse | goods stored per customer and warehouse | Planned |
| InventoryMovement | `wh.InventoryMovements` | Warehouse | immutable receipt/dispatch/transfer/damage records | Planned |
| Quotation | `sales.Quotations` (+ `QuotationLines`) | Sales | priced offer, approval subject | **Implemented** |
| SalesOrder | `sales.SalesOrders` | Sales | confirmed customer order | **Implemented** |
| Shipment | `ops.Shipments` | Operations | physical movement of goods | **Implemented** |
| ShipmentTracking | `ops.ShipmentTracking` | Operations | status history (traceability) | **Implemented** |
| ShipmentAssignment | `ops.ShipmentAssignments` | Operations | driver/carrier/vehicle per shipment, with history | **Implemented** |
| Driver | `org.Drivers` | HR / Vendors | internal (employee) or external (carrier) driver | **Implemented** |
| PurchaseRequest | `proc.PurchaseRequests` | Procurement | need for external transport | Planned (sequence exists) |
| PurchaseOrder | `proc.PurchaseOrders` | Procurement | commitment to a vendor | Planned (sequence exists) |
| VendorInvoice | `fin.VendorInvoices` | Finance | vendor bill, matched to PO | Planned (sequence exists) |
| CustomerInvoice | `fin.CustomerInvoices` | Finance | bill to customer per delivered shipment | Planned (sequence exists) |
| Payment | `fin.Payments` | Finance | money in (customer) / out (vendor) | Planned (sequence exists) |
| Expense | `fin.Expenses` | Finance | other costs per shipment or cost centre | Planned |
| ApprovalRequest | `approval.ApprovalRequests` | Approvals | one approval case per document | **Implemented** |
| ApprovalHistory | `approval.ApprovalHistory` | Approvals | submitted/approved/rejected actions | **Implemented** |
| Notification | `ntf.Notifications` | Notifications | log of e-mails/in-app messages | Planned |
| AuditLog | `audit.AuditLogs` | Administration | automatic change history | **Implemented** |

### 3.2 Extra tables and why they exist

| Table | Purpose |
|---|---|
| `org.JobPositions` | HR requirement "departments and job positions" |
| `sales.ShipmentRequests` | step 1 of the scenario; the customer's request exists before any price |
| `sales.QuotationLines` | priced charges (freight, handling, insurance, storage, customs); totals are computed from them |
| `approval.ApprovalPolicies` | configurable approval rules (amount range → role/department) |
| `outbox.OutboxMessages` | reliable business events between modules |
| `identity.UserRoles/UserClaims/UserLogins/UserTokens` | standard ASP.NET Core Identity tables |
| `numbering.*` sequences | concurrency-safe document numbers |
| `proc.VendorQuotations` (planned) | carrier quotes compared before a PO |
| `vendor.VendorServiceRates` (planned) | price list per route/vehicle type, used by quotations and PO checks |
| `wh.DamageReports` (planned) | damaged or missing goods reporting |

---

## 4. Table definitions (Implemented)

Audit columns (`CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`) are omitted below for tables that have them.

| Table | Columns (PK **bold**, FK *italic*, `?` = nullable) |
|---|---|
| `org.Companies` | **Id**, Name nvarchar(200), BaseCurrency nchar(3), TaxNumber? |
| `org.Departments` | **Id**, *CompanyId*, Code nvarchar(20), Name nvarchar(100), IsActive |
| `org.JobPositions` | **Id**, *DepartmentId*, Title nvarchar(100) |
| `org.Employees` | **Id**, EmployeeNumber nvarchar(20), FirstName, LastName, Email nvarchar(256), Phone?, *DepartmentId*, *JobPositionId*, HireDate date, Status int |
| `org.Drivers` | **Id**, Type int, *EmployeeId?*, *CarrierVendorId?*, ExternalName?, ExternalPhone?, LicenseNumber nvarchar(50), LicenseExpiry date, IsAvailable |
| `crm.Customers` | **Id**, Code nvarchar(20), Name nvarchar(200), TaxNumber?, Email, Phone?, Billing{Line1, City, Country, PostalCode?}, CreditLimit decimal(18,2), PaymentTermsDays int, IsActive |
| `crm.CustomerContacts` | **Id**, *CustomerId*, FullName, Email, Phone?, JobTitle?, IsPrimary |
| `vendor.Vendors` | **Id**, Code nvarchar(20), Name, Type int, Status int, Email, Phone?, TaxNumber?, Line1, City, Country, PostalCode?, BlockReason? |
| `sales.ShipmentRequests` | **Id**, Number nvarchar(30), *CustomerId*, *CustomerContactId?*, Origin{…}, Destination{…}, Cargo{Description, WeightKg, VolumeCbm, Pieces}, RequestedPickupDate date, Notes?, Status |
| `sales.Quotations` | **Id**, Number, *ShipmentRequestId*, *CustomerId*, Currency nchar(3), ValidUntil date, TaxRate decimal(5,4), Status, RejectionReason?, *SalesOrderId?*, Subtotal, TaxAmount, Total |
| `sales.QuotationLines` | **Id**, *QuotationId*, ChargeType int, Description nvarchar(300), Quantity decimal(12,3), UnitPrice, LineTotal |
| `sales.SalesOrders` | **Id**, Number, *QuotationId*, *CustomerId*, Origin{…}, Destination{…}, Cargo{…}, RequestedPickupDate, Currency nchar(3), Subtotal, TaxAmount, Total, Status, CancellationReason? |
| `ops.Shipments` | **Id**, Number, *SalesOrderId*, *CustomerId*, Origin{…}, Destination{…}, Cargo{…}, PlannedPickupDate, PlannedDeliveryDate, DispatchedAtUtc?, DeliveredAtUtc?, Status, RequiresExternalCarrier, *OriginWarehouseId?*, DelayReason?, ReceivedByName?, ProofOfDeliveryReference?, CancellationReason? |
| `ops.ShipmentTracking` | **Id**, *ShipmentId*, Status, Location?, Note?, OccurredAtUtc |
| `ops.ShipmentAssignments` | **Id**, *ShipmentId*, *CarrierVendorId?*, *DriverId*, VehiclePlate?, AssignedAtUtc, ReleasedAtUtc?, IsActive |
| `approval.ApprovalPolicies` | **Id**, Name, DocumentType, MinAmount, MaxAmount?, RequiredRole nvarchar(100), *ApproverDepartmentId?*, IsActive |
| `approval.ApprovalRequests` | **Id**, DocumentType, DocumentId, DocumentNumber, Amount, Currency nchar(3), *PolicyId?*, RequiredRole, *ApproverDepartmentId?*, Status, *RequestedByUserId*, RequestedAtUtc, *DecidedByUserId?*, DecidedAtUtc?, DecisionComment? |
| `approval.ApprovalHistory` | **Id**, *ApprovalRequestId*, Action int, *ActorUserId*, Comment?, OccurredAtUtc |
| `audit.AuditLogs` | **Id** bigint, TimestampUtc, UserId?, UserName?, Action int, EntityName, EntityId, OldValues? (JSON), NewValues? (JSON), ChangedColumns?, TraceId? |
| `outbox.OutboxMessages` | **Id**, Type nvarchar(500), Content (JSON), OccurredOnUtc, ProcessedOnUtc?, Attempts, Error? |
| `identity.Users` | **Id**, FullName, *EmployeeId?*, *DepartmentId?*, IsActive + standard Identity columns |

---

## 5. Planned tables

| Table | Key columns |
|---|---|
| `wh.Warehouses` | **Id**, Code UK, Name, Address{…}, CapacityCbm decimal(12,3), *VendorId?* (rented), IsActive |
| `wh.InventoryItems` | **Id**, *WarehouseId*, *CustomerId*, Sku, Description, QuantityOnHand decimal(12,3), VolumeCbm · UK(WarehouseId, CustomerId, Sku) |
| `wh.InventoryMovements` | **Id**, *InventoryItemId*, *ShipmentId?*, Type (Receipt/Dispatch/Transfer/Adjustment/Damage), Quantity, OccurredAtUtc, Reference · append-only |
| `vendor.VendorContracts` | **Id**, *VendorId*, ValidFrom, ValidTo, PaymentTermsDays, Status · CK(ValidTo > ValidFrom) |
| `vendor.VendorServiceRates` | **Id**, *VendorContractId*, OriginCity, DestinationCity, VehicleType, PricePerTrip, PricePerKg |
| `proc.PurchaseRequests` | **Id**, Number UK, *ShipmentId*, Reason, Status, *RequestedByUserId* |
| `proc.VendorQuotations` | **Id**, *PurchaseRequestId*, *VendorId*, Amount, TransitDays, ValidUntil, IsSelected · filtered UK one selected per request |
| `proc.PurchaseOrders` | **Id**, Number UK, *VendorId*, *ShipmentId*, *VendorQuotationId?*, Subtotal, TaxAmount, Total, Status |
| `fin.CustomerInvoices` | **Id**, Number UK, *CustomerId*, *ShipmentId* UK, *SalesOrderId*, IssueDate, DueDate, Subtotal, TaxAmount, Total, AmountPaid, Status · CK(AmountPaid ≤ Total) |
| `fin.VendorInvoices` | **Id**, Number UK, VendorReference, *VendorId*, *PurchaseOrderId*, Total, DueDate, AmountPaid, Status |
| `fin.Payments` | **Id**, Number UK, Direction (Incoming/Outgoing), *CustomerInvoiceId?* / *VendorInvoiceId?*, Amount, Method, PaidAtUtc, ExternalReference · CK(exactly one invoice FK) |
| `fin.Expenses` | **Id**, *ShipmentId?*, Category, Amount, IncurredOn, *VendorId?* |
| `ntf.Notifications` | **Id**, Channel (Email/InApp), Recipient, *CustomerId?* / *UserId?*, Subject, Body, RelatedEntity, RelatedEntityId, Status, SentAtUtc?, Error? |

---

## 6. Important indexes

| Index | Table | Why |
|---|---|---|
| UX `Code` | Customers, Vendors | business key lookups, no duplicate master data |
| UX `(CompanyId, Code)` | Departments | department code unique per company |
| UX `(DepartmentId, Title)` | JobPositions | no duplicate positions |
| UX `EmployeeNumber`, UX `Email` | Employees | HR identity |
| UX `LicenseNumber`; UX `EmployeeId` WHERE NOT NULL | Drivers | one driver record per licence / per employee |
| UX `(CustomerId, Email)`; UX `CustomerId` WHERE `IsPrimary = 1` | CustomerContacts | no duplicate contacts; exactly one primary |
| `(Type, Status)` | Vendors | "approved carriers" list |
| UX `Number` | ShipmentRequests, Quotations, SalesOrders, Shipments | document lookup |
| `(CustomerId, Status)` | ShipmentRequests, Quotations, SalesOrders | customer screens |
| UX `QuotationId` | SalesOrders | one order per quotation (idempotent conversion) |
| `(Status, PlannedDeliveryDate)` | Shipments | operations board, delayed shipments KPI |
| `(CustomerId, CreatedAtUtc)` | Shipments | customer history, revenue by customer |
| `SalesOrderId` | Shipments | order → shipment join |
| `(ShipmentId, OccurredAtUtc)` | ShipmentTracking | timeline |
| UX `ShipmentId` WHERE `IsActive = 1` | ShipmentAssignments | one active assignment |
| `(CarrierVendorId, AssignedAtUtc)` | ShipmentAssignments | shipments per vendor, vendor dashboard |
| `(DocumentType, IsActive, MinAmount)` | ApprovalPolicies | policy lookup |
| `(Status, RequiredRole)` | ApprovalRequests | "my pending approvals" |
| UX `(DocumentType, DocumentId)` WHERE `Status = 1` | ApprovalRequests | only one pending approval per document |
| `(ApprovalRequestId, OccurredAtUtc)` | ApprovalHistory | history timeline |
| `(EntityName, EntityId)`, `TimestampUtc`, `UserId` | AuditLogs | record history, time and user searches |
| `(ProcessedOnUtc, OccurredOnUtc)` | OutboxMessages | poller query |
| Planned: UX `ShipmentId` on CustomerInvoices; `(Status, DueDate)` on invoices; `(WarehouseId, CustomerId, Sku)` | Finance, Warehouse | one invoice per shipment, AR/AP ageing, stock lookup |

---

## 7. Status and life-cycle definitions

| Entity | Values (`int`) | Terminal |
|---|---|---|
| ShipmentRequestStatus | 1 New, 2 Quoted, 3 Cancelled | Cancelled |
| QuotationStatus | 1 Draft, 2 PendingApproval, 3 Approved, 4 Rejected, 5 ConvertedToOrder, 6 Cancelled | ConvertedToOrder, Cancelled |
| SalesOrderStatus | 1 Confirmed, 2 InFulfillment, 3 Completed, 4 Cancelled | Completed, Cancelled |
| ShipmentStatus | 1 Created, 2 AwaitingCarrier, 3 Scheduled, 4 Dispatched, 5 InTransit, 6 Delayed, 7 OutForDelivery, 8 Delivered, 9 Cancelled | Delivered, Cancelled |
| ApprovalStatus | 1 Pending, 2 Approved, 3 Rejected | Approved, Rejected |
| ApprovalAction (history) | 1 Submitted, 2 Approved, 3 Rejected | – |
| ApprovableDocumentType | 1 Quotation, 2 PurchaseOrder, 3 VendorInvoice | – |
| VendorStatus | 1 PendingApproval, 2 Approved, 3 Blocked | – |
| VendorType | 1 Carrier, 2 WarehouseProvider, 3 Supplier, 4 ServiceProvider | – |
| DriverType | 1 Internal, 2 External | – |
| EmploymentStatus | 1 Active, 2 OnLeave, 3 Terminated | – |
| ChargeType | 1 Freight, 2 Handling, 3 Insurance, 4 Storage, 5 Customs, 99 Other | – |
| AuditAction | 1 Created, 2 Updated, 3 Deleted | – |

Allowed transitions (state diagrams) are in `Shipment_Company_Business_Analysis.md` section 5; the shipment transitions are coded in `ShipmentLifecycle`.

---

## 8. Data integrity constraints

| Constraint | Table | Rule |
|---|---|---|
| `CK_Customers_CreditLimit` | Customers | `CreditLimit >= 0` |
| `CK_Customers_PaymentTerms` | Customers | `PaymentTermsDays BETWEEN 0 AND 365` |
| `CK_Drivers_Owner` | Drivers | internal driver has `EmployeeId` and no carrier; external driver has `CarrierVendorId` and name, no employee |
| `CK_Quotations_TaxRate` | Quotations | `TaxRate BETWEEN 0 AND 1` |
| `CK_Quotations_Total` | Quotations | `Total = Subtotal + TaxAmount` |
| `CK_QuotationLines_Quantity` | QuotationLines | `Quantity > 0` |
| `CK_Shipments_Dates` | Shipments | `PlannedDeliveryDate >= PlannedPickupDate` |
| `CK_Shipments_Delivered` | Shipments | `Status <> 8 (Delivered) OR DeliveredAtUtc IS NOT NULL` |
| `CK_ApprovalPolicies_Range` | ApprovalPolicies | `MaxAmount IS NULL OR MaxAmount > MinAmount` |
| Unique / filtered unique indexes | see section 6 | one order per quotation, one pending approval per document, one active assignment, one primary contact |
| Foreign keys (Restrict) | all cross-module links | no orphan documents; master data cannot be deleted while referenced |
| Domain rules (application level) | aggregates | state machine, no self-approval, approved carrier only, etc. (`Shipment_Company_Business_Analysis.md` §6) |

Rules are enforced twice where it matters: in the domain (clear error message, 422) and in the database (last line of defence against concurrency or direct SQL).

---

## 9. Sample seed data

Seeded by `DbInitializer` on the first start in Development, through the domain factories (so seed data obeys the same rules as API data).

| Area | Records |
|---|---|
| Company | Nile Express Logistics (EGP, tax no. EG-300-123-456) |
| Departments (9) | MGMT Management, SALES Sales & CRM, OPS Operations, WH Warehouse, PROC Procurement, FIN Finance & Accounting, HR Human Resources, VEND Vendor Management, ADMIN Administration |
| Job positions (11) | General Manager, Sales Manager, Sales Agent, Operations Manager, Operations Agent, Driver, Warehouse Clerk, Procurement Officer, Finance Officer, HR Officer, System Administrator |
| Employees (13) | E001 Karim Fathy (GM) … E010 Tarek Ibrahim (Admin), plus drivers E011 Mahmoud Reda, E012 Islam Kamal, E013 Walid Sherif |
| Users (10) | one per role, e-mail `first.last@nileexpress.test`, password `Passw0rd!` |
| Vendors (4) | V-CAR-01 FastLane Trucking (approved), V-CAR-02 Sinai Freight Co. (approved), V-CAR-03 Delta Haulage (**pending**, for the approval demo), V-WH-01 Canal Storage Services (approved) |
| Drivers (5) | 3 internal (E011–E013), 2 external: Hassan Mahmoud (FastLane), Ramy Fouad (Sinai Freight) |
| Customers (4) | C-1001 Delta Electronics (credit 500K, 30 days, 2 contacts), C-1002 Alexandria Textiles (250K, 45 days), C-1003 Red Sea Pharma (750K, 30 days), C-1004 Giza Foods (150K, 15 days) |
| Approval policies (5) | Quotation < 50K → SalesManager (SALES); Quotation ≥ 50K → GeneralManager; PO < 20K → OperationsManager (OPS); PO ≥ 20K → GeneralManager; Vendor invoices → FinanceOfficer (FIN) |
| Roles & permissions | 10 roles with permission claims from `Permissions.ByRole`, re-synced on every start |

Transactional demo data (requests, quotations, shipments) is created by running the end-to-end scenario through the API (Postman collection `docs/ShipmentERP.postman_collection.json`, see `API_Documentation.md`), so the audit log and outbox show a real history. A seeded "historical" data set for dashboards (about 50 delivered shipments over 6 months) is planned together with the BI module.
