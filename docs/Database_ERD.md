# Database Design and ERD

> Part 7 of Task 9 – entity relationship design for ShipmentERP.
> Date: 2 December 2026. Source of truth: the EF Core migrations in `ShipmentERP.Infrastructure/Persistence/Migrations` (`InitialCreate`, `AddProcurement`, `AddFinanceAndNotifications` and the migration for warehouse, BI, HR and agreements).

All tables in this document are **Implemented**.

### Coverage of the Part 7 requirements

| Requirement from the task | Section |
|---|---|
| ERD covering the main entities | [2](#2-erd) |
| Minimum entity list (29 entities) – mapping and business purpose | [3](#3-entity-catalogue) |
| Primary and foreign keys | [4](#4-table-definitions-implemented), [5](#5-table-definitions-procurement-finance-warehouse-hr-and-agreements) |
| Important indexes | [6](#6-important-indexes) |
| Status and life-cycle definitions | [7](#7-status-and-life-cycle-definitions) |
| Data integrity constraints | [8](#8-data-integrity-constraints) |
| Sample seed data | [9](#9-sample-seed-data) |
| Tables not in the task list, with business purpose | [3.2](#32-extra-tables-and-why-they-exist) |

---

## 1. Conventions

| Convention | Rule |
|---|---|
| Schemas | one per module: `org`, `crm`, `sales`, `ops`, `vendor`, `approval`, `proc`, `fin`, `wh`, `ntf`, `audit`, `outbox`, `identity`, `numbering` (BI reads these schemas directly; it owns no tables) |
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
    Vendor ||--o{ VendorContract : "signs"
    VendorContract ||--o{ VendorServiceRate : "route rates"
    Customer ||--o{ CustomerContract : "signs"
    Customer ||--o{ CustomerInteraction : "communication"
    Employee ||--o{ AttendanceRecord : "attendance"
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
    Shipment ||--o| CustomerInvoice : "invoiced"
    CustomerInvoice ||--o{ Payment : "paid by"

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

### 2.3 Procure-to-pay, warehouse, finance and cross-cutting tables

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
    Shipment |o--o{ InventoryMovement : "dispatch"
    Warehouse |o--o{ Shipment : "origin"
    Vendor |o--o{ Warehouse : "rented from"
    Vendor ||--o{ VendorEvaluation : "evaluated"
    PurchaseOrder |o--o| VendorEvaluation : "job evaluated"
    ApprovalPolicy |o--o{ ApprovalRequest : "chosen by"
    ApprovalRequest ||--|{ ApprovalHistory : "history"
    Customer |o--o{ Notification : receives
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
| VendorContract | `vendor.VendorContracts` (+ `VendorServiceRates`) | Vendors | validity, payment terms, agreed route rates (used to price carrier quotations) | **Implemented** |
| Warehouse | `wh.Warehouses` | Warehouse | storage locations, capacity; FK from `ops.Shipments.OriginWarehouseId` | **Implemented** |
| InventoryItem | `wh.InventoryItems` | Warehouse | goods stored per customer, SKU and warehouse; quantity changes only through movements | **Implemented** |
| InventoryMovement | `wh.InventoryMovements` | Warehouse | immutable receipt / dispatch / damaged / missing records | **Implemented** |
| Quotation | `sales.Quotations` (+ `QuotationLines`) | Sales | priced offer, approval subject | **Implemented** |
| SalesOrder | `sales.SalesOrders` | Sales | confirmed customer order | **Implemented** |
| Shipment | `ops.Shipments` | Operations | physical movement of goods | **Implemented** |
| ShipmentTracking | `ops.ShipmentTracking` | Operations | status history (traceability) | **Implemented** |
| ShipmentAssignment | `ops.ShipmentAssignments` | Operations | driver/carrier/vehicle per shipment, with history | **Implemented** |
| Driver | `org.Drivers` | HR / Vendors | internal (employee) or external (carrier) driver | **Implemented** |
| PurchaseRequest | `proc.PurchaseRequests` (+ `VendorQuotations`) | Procurement | need for external transport, carrier quotes | **Implemented** |
| PurchaseOrder | `proc.PurchaseOrders` | Procurement | commitment to a vendor, approved by policy | **Implemented** |
| VendorInvoice | `fin.VendorInvoices` | Finance | vendor bill, matched to PO, approved by Finance | **Implemented** |
| CustomerInvoice | `fin.CustomerInvoices` | Finance | bill to customer per delivered shipment (issued automatically) | **Implemented** |
| Payment | `fin.Payments` | Finance | money in (customer) / out (vendor) | **Implemented** |
| Expense | `fin.Expenses` | Finance | other costs per shipment, or overheads | **Implemented** |
| ApprovalRequest | `approval.ApprovalRequests` | Approvals | one approval case per document | **Implemented** |
| ApprovalHistory | `approval.ApprovalHistory` | Approvals | submitted/approved/rejected actions | **Implemented** |
| Notification | `ntf.Notifications` | Notifications | queued and sent e-mails, with retries | **Implemented** |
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
| `proc.VendorQuotations` | carrier quotes compared before a PO |
| `vendor.VendorServiceRates` | agreed price per route (rate per kg, minimum charge, transit days), used to quote carriers |
| `proc.VendorEvaluations` | Procurement's vendor evaluation (on time, quality, communication, 1–5); feeds the vendor dashboard |
| `org.AttendanceRecords` | HR attendance overview (check-in/out, late, absent, leave) |
| `crm.CustomerContracts` | customer contracts (validity, agreed discount) – Sales & CRM requirement |
| `crm.CustomerInteractions` | customer communication history (calls, e-mails, meetings) |
| Damaged/missing goods | recorded as `InventoryMovements` of type Damaged/Missing with a reason (no separate table needed) |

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

## 5. Table definitions (procurement, finance, warehouse, HR and agreements)

| Table | Columns (PK **bold**, FK *italic*, `?` = nullable) and keys |
|---|---|
| `proc.PurchaseRequests` | **Id**, Number UK, *ShipmentId*, Reason, Status, CancellationReason? · filtered UK `ShipmentId` WHERE Status IN (Open, Quoted, Ordered) |
| `proc.VendorQuotations` | **Id**, *PurchaseRequestId* (cascade), *VendorId*, Amount, Currency nchar(3), TransitDays, ValidUntil, Notes?, IsSelected · UK (PurchaseRequestId, VendorId); filtered UK one selected per request; CK Amount > 0, TransitDays > 0 |
| `proc.PurchaseOrders` | **Id**, Number UK, *PurchaseRequestId*, *VendorQuotationId*, *ShipmentId*, *VendorId*, Amount, Currency, Status, RejectionReason?, CancellationReason? · filtered UK one active PO per request; CK Amount > 0 |
| `proc.VendorEvaluations` | **Id**, *VendorId*, *PurchaseOrderId?*, EvaluatedOn date, OnTimeScore, QualityScore, CommunicationScore, Comment? · CK scores BETWEEN 1 AND 5; filtered UK PurchaseOrderId WHERE NOT NULL |
| `fin.CustomerInvoices` | **Id**, Number UK, *CustomerId*, *ShipmentId*, *SalesOrderId*, Currency, Subtotal, TaxAmount, Total, AmountPaid, InvoiceDate, DueDate, Status, CancellationReason? · filtered UK ShipmentId for active statuses; CK AmountPaid ≤ Total, DueDate ≥ InvoiceDate, Total = Subtotal + TaxAmount |
| `fin.VendorInvoices` | **Id**, Number UK, VendorReference, *VendorId*, *PurchaseOrderId*, *ShipmentId*, Currency, Total, AmountPaid, InvoiceDate, DueDate, Status, RejectionReason? · filtered UK one active invoice per PO; CK AmountPaid ≤ Total |
| `fin.Payments` | **Id**, Number UK, Direction, *CustomerInvoiceId?*, *VendorInvoiceId?*, Amount, Currency, Method, PaidOn, Reference? · CK Amount > 0; CK exactly one invoice FK |
| `fin.Expenses` | **Id**, *ShipmentId?*, *VendorId?*, Category, Description, Amount, Currency, IncurredOn · CK Amount > 0 |
| `ntf.Notifications` | **Id**, Channel, Topic, SourceEventId, RelatedEntityId, *CustomerId?*, Recipient, Subject, Body nvarchar(4000), Status, Attempts, SentAtUtc?, LastError? · UK (SourceEventId, Recipient) – idempotent handlers |
| `wh.Warehouses` | **Id**, Code UK, Name, Line1, City, Country, PostalCode?, CapacityCbm decimal(12,3), *ProviderVendorId?*, IsActive · CK CapacityCbm > 0 |
| `wh.InventoryItems` | **Id**, *WarehouseId*, *CustomerId*, Sku nvarchar(50), Description, QuantityOnHand decimal(12,3), VolumePerUnitCbm, RowVersion · UK (WarehouseId, CustomerId, Sku); CK QuantityOnHand ≥ 0 |
| `wh.InventoryMovements` | **Id**, *InventoryItemId* (cascade), Type (Receipt/Dispatch/Damaged/Missing), QuantityChange (signed), *ShipmentId?*, Reference?, Reason?, OccurredAtUtc · append-only; CK QuantityChange ≠ 0 |
| `org.AttendanceRecords` | **Id**, *EmployeeId*, WorkDate date, Status (Present/Late/Absent/OnLeave), CheckInUtc?, CheckOutUtc?, Note? · UK (EmployeeId, WorkDate); CK CheckOutUtc ≥ CheckInUtc |
| `vendor.VendorContracts` | **Id**, Number UK, *VendorId*, StartDate, EndDate, PaymentTermsDays, Currency, Status, TerminationReason? · CK EndDate ≥ StartDate |
| `vendor.VendorServiceRates` | **Id**, *VendorContractId* (cascade), OriginCity, DestinationCity, RatePerKg decimal(5,4)…, MinimumCharge, TransitDays · UK (VendorContractId, OriginCity, DestinationCity); CK RatePerKg > 0, TransitDays > 0 |
| `crm.CustomerContracts` | **Id**, Number UK, *CustomerId*, StartDate, EndDate, DiscountRate decimal(5,4), Terms?, Status, TerminationReason? · CK EndDate ≥ StartDate; CK DiscountRate BETWEEN 0 AND 0.5 |
| `crm.CustomerInteractions` | **Id**, *CustomerId*, *ContactId?*, Channel, Direction, Subject, Notes?, OccurredAtUtc |

`ops.Shipments.OriginWarehouseId` is now a foreign key to `wh.Warehouses` (Restrict).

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
| filtered UX `ShipmentId` (active) on CustomerInvoices; filtered UX `PurchaseOrderId` (active) on VendorInvoices; filtered UX one active PO per purchase request | Finance, Procurement | a document is never counted twice |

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
| `(WarehouseId, CustomerId, Sku)` UX; `(InventoryItemId, OccurredAtUtc)`; `(Type, OccurredAtUtc)` | InventoryItems / InventoryMovements | stock lookup, stock history, damage reports |
| `(VendorId, Status, StartDate, EndDate)` | VendorContracts | effective contract lookup when quoting |
| `(VendorId, EvaluatedOn)` | VendorEvaluations | vendor dashboard quality score |
| `(EmployeeId, WorkDate)` UX; `(WorkDate, Status)` | AttendanceRecords | one record per day, attendance overview |
| `(CustomerId, OccurredAtUtc)` | CustomerInteractions | communication history |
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

| Warehouses (3) + opening stock | WH-ALX Alexandria Port, WH-CAI Cairo Ring Road Hub, WH-ISM Ismailia Free Zone (rented from V-WH-01); 5 stock lines for the four customers |
| History for BI (≈ 60 shipments) | six months of shipments created through the domain (request → quotation → order → shipment → PO → dispatch → delivery → invoices → payments): own fleet and carriers, on time / late / delayed / cancelled / future, paid / partly paid / open invoices, vendor invoices and payments, own-fleet fuel and tolls, monthly warehouse rent, vendor evaluations |
| Contracts | VC-FASTLANE-01 and VC-SINAI-01 with route rates; CC-DELTA-01 (5 % discount), CC-REDSEA-01 (3 %) |
| Attendance | last two weeks (Sunday–Thursday) for active employees, with some late arrivals and absences |
| Customer interactions | a quarterly review meeting and a delay enquiry for Delta Electronics |

Each seeding step runs once and is idempotent (it checks for its own data), so a database created before a module existed receives that module's demo data on the next start. History records are created with their domain events cleared, so they do not send e-mails or create invoices twice. New transactions are created by running the end-to-end scenario through the API (Postman collection `docs/ShipmentERP.postman_collection.json`).
