# Shipment Company Business Analysis

> Part 3 of Task 9 – business case for the ShipmentERP prototype.
> Analysis date: 1 December 2026. Status updated 2 December 2026.

This document describes the fictional company the prototype is built for, its departments, what each department owns and needs from the others, and the business rules that the ERP has to enforce. Every capability is marked:

- **Implemented** – exists in the current source code (`src/`).
- **Simulated** – implemented against a mock adapter behind an interface (e-mail, carrier rates).
- **Planned** – designed here, not yet in the code (only a few items remain, listed in section 9).

### Coverage of the Part 3 requirements

| Requirement from the task | Section |
|---|---|
| Company scenario | [1](#1-company-scenario) |
| Departments to include (9 departments and their capabilities) | [3](#3-departments-capabilities-and-ownership) |
| Which department owns which master data | [4](#4-master-data-ownership) |
| Business documents and their life cycles | [5](#5-business-documents-and-life-cycles) |
| Business rules the ERP must enforce | [6](#6-business-rules) |
| Roles and what each role can do | [7](#7-roles-and-responsibilities) |
| KPIs per department | [8](#8-department-kpis) |
| Prototype scope (implemented vs simulated vs planned) | [9](#9-prototype-scope) |

---

## 1. Company scenario

**Nile Express Logistics** (seeded as the demo company) is a mid-sized Egyptian freight company headquartered in Cairo, working in EGP.

- **Customers** are manufacturers and distributors (electronics, textiles, pharma, food) that need goods moved between cities, ports and industrial zones.
- **Own fleet:** a small number of company trucks with employed drivers.
- **External carriers:** when the own fleet is busy or the route is outside its coverage (e.g. Sinai, Upper Egypt), the company subcontracts the transport to approved carrier vendors.
- **Warehouses:** goods can be received, stored and dispatched from company or rented warehouses.
- **Money flow:** the company invoices the customer for the shipment and pays the carrier/vendor for subcontracted work. The difference is the shipment profit.

The company's main problem before ERP (the "as-is" situation used to justify the project):

| Pain point | Cause |
|---|---|
| Sales promise prices that Operations cannot deliver at a profit | Quotations are prepared in Excel without seeing carrier costs |
| Finance invoices late or wrong | Finance learns about deliveries by phone/email |
| Customer data is different in every department | Sales, Operations and Finance each keep their own customer list |
| Nobody can answer "how much did we earn on shipment X?" | Revenue (Finance) and carrier cost (Procurement) are in different files |
| Large purchases are approved verbally | No recorded approval policy or history |

The ERP's goal is to make one shipment traceable from the first customer request to the final profit figure, with each department working on the same records.

---

## 2. Value chain overview

```mermaid
flowchart LR
    C([Customer]) --> S[Sales & CRM<br/>request, quotation, order]
    S --> O[Operations<br/>shipment, assignment, tracking]
    O --> W[Warehouse<br/>stock, dispatch]
    O --> P[Procurement<br/>carrier quotes, PO]
    P --> V[Vendors<br/>carriers, contracts, rates]
    O --> F[Finance<br/>invoice, AP/AR, P&L]
    P --> F
    HR[HR<br/>employees, drivers] --> O
    A[Admin & Security<br/>users, roles, policies, audit] -.-> S & O & W & P & F
    S & O & W & P & F --> M[Management<br/>dashboards, approvals]
```

---

## 3. Departments, capabilities and ownership

For each department: what it **does**, what data it **owns** (only this department creates/changes it), what it **consumes** from others, and the current status.

### 3.1 Management

| Capability | Status |
|---|---|
| Company-wide executive dashboard (shipments, revenue, cost, profit) | **Implemented** – `GET /api/dashboards/executive` |
| Financial and operational performance | **Implemented** – finance and operations dashboards, shipment profitability |
| Department KPIs | **Implemented** – executive dashboard `departments` section and one dashboard per department |
| Business reports with export | **Implemented** – Excel/PDF export of every dashboard, drill-down to shipments |
| Approval overview (all approvals, filter by status/type) | **Implemented** – `GET /api/approvals` |
| Approve large quotations and purchase orders | **Implemented** (policies "50K and above" / "20K and above" → GeneralManager) |

- **Owns:** nothing transactional; owns approval decisions at the top of each policy.
- **Consumes:** aggregated data from every module.

### 3.2 Sales & CRM

| Capability | Status |
|---|---|
| Customer management (create, update, activate/deactivate) | **Implemented** |
| Customer contacts (one primary contact per customer) | **Implemented** |
| Shipment requests from customers | **Implemented** |
| Quotations with lines (freight, handling, insurance, …) and tax | **Implemented** |
| Submit quotation for approval, revise after rejection | **Implemented** |
| Sales orders (created automatically from an approved quotation) | **Implemented** |
| Customer contracts (validity, agreed discount) | **Implemented** – `/api/customer-contracts` |
| Customer communication history | **Implemented** – logged interactions + sent notifications, `/api/customers/{id}/communication-history` |

- **Owns:** Customer, CustomerContact, CustomerContract, CustomerInteraction, ShipmentRequest, Quotation, SalesOrder.
- **Consumes:** approval decisions (Approvals), shipment status (Operations) to show the customer where the order is.

### 3.3 Operations & Shipment Management

| Capability | Status |
|---|---|
| Create a shipment from a confirmed sales order | **Implemented** |
| Shipment life cycle as a state machine with tracking history | **Implemented** |
| Pickup and delivery scheduling (planned dates) | **Implemented** |
| Flag "requires external carrier" | **Implemented** |
| Driver and carrier assignment (with re-assignment history) | **Implemented** |
| Dispatch from a warehouse | **Implemented** – stock movements and shipment dispatch in one transaction |
| Delays and exception handling (reason, new planned date) | **Implemented** |
| Delivery confirmation (received by, proof-of-delivery reference) | **Implemented** |
| Shipment documentation (waybill, POD file upload) | Partly – POD reference and receiver are recorded; file upload planned |

- **Owns:** Shipment, ShipmentTracking, ShipmentAssignment.
- **Consumes:** SalesOrder (Sales), Driver (HR), carrier Vendor (Vendors), Warehouse (Warehouse), PurchaseOrder (Procurement).

### 3.4 Warehouse & Inventory

| Capability | Status |
|---|---|
| Warehouse master data (own and rented) | **Implemented** |
| Incoming and outgoing goods | **Implemented** – receipts (capacity-checked) and dispatches |
| Inventory movements (receipt, dispatch, damaged, missing) | **Implemented** – append-only, stock never negative |
| Stock availability per warehouse | **Implemented** – `/api/warehouses/{id}/availability` |
| Shipment-to-warehouse relationship | **Implemented** – FK `OriginWarehouseId`, movements linked to the shipment |
| Damaged or missing goods reporting | **Implemented** – `/api/inventory-items/{id}/losses` |

- **Owns:** Warehouse, InventoryItem, InventoryMovement.
- **Consumes:** Shipment (Operations), Customer (goods are stored on behalf of customers).

### 3.5 Procurement

| Capability | Status |
|---|---|
| Purchase requests (opened automatically when a shipment needs an external carrier) | **Implemented** |
| Vendor quotations (several approved carriers quote for one request) | **Implemented** |
| Vendor selection (winning quotation becomes the PO) | **Implemented**; quotations can be collected automatically from contracts and the carrier API |
| Purchase orders (draft → pending approval → approved / rejected / cancelled) | **Implemented** |
| Purchase approvals by amount (`<20K` → OperationsManager, `≥20K` → GeneralManager) | **Implemented** |
| Vendor invoices (matched to an approved PO, amount ≤ PO) and vendor evaluation (1–5 scores) | **Implemented** |

- **Owns:** PurchaseRequest, VendorQuotation, PurchaseOrder, VendorEvaluation.
- **Consumes:** Shipment (Operations), Vendor and VendorContract (Vendors), approvals.

### 3.6 Finance & Accounting

| Capability | Status |
|---|---|
| Customer invoices (generated from delivered shipments) | **Implemented** – automatic on `ShipmentDelivered` |
| Vendor invoices and payments | **Implemented** – approved by FinanceOfficer, then paid |
| Expenses (linked to a shipment, or overheads) | **Implemented** |
| Revenue recognition on delivery | **Implemented** – invoice issued on delivery |
| Accounts receivable / payable and ageing | **Implemented** – receivables aging and payables in the finance dashboard |
| Profit and loss summary, shipment profitability | **Implemented** |

- **Owns:** CustomerInvoice, VendorInvoice, Payment, Expense.
- **Consumes:** SalesOrder totals (Sales), Shipment delivery (Operations), PurchaseOrder (Procurement), Customer and Vendor master data.

### 3.7 Human Resources

| Capability | Status |
|---|---|
| Employee records | **Implemented** – hire, transfer, leave, termination, details |
| Departments and job positions | **Implemented** |
| Driver records – internal (employee) or external (carrier) | **Implemented** |
| Attendance overview | **Implemented** – check-in/out with late detection, absences, overview per employee |
| Employee assignments (driver ↔ shipment) | **Implemented** via ShipmentAssignment |

- **Owns:** Employee, Department, JobPosition, Driver, AttendanceRecord.
- **Consumes:** nothing; HR is a master-data provider for Operations and Security.

### 3.8 Vendor & Partner Management

| Capability | Status |
|---|---|
| Vendor registration (carrier, warehouse provider, supplier, service provider) | **Implemented** |
| Vendor approval and blocking (only approved vendors can be used) | **Implemented** |
| Carrier management (external drivers linked to carrier) | **Implemented** |
| Vendor contracts and service rates | **Implemented** – contract rates price carrier quotations |
| Vendor performance (on-time %, delays, cost, quality) | **Implemented** – `/api/vendors/{id}/performance`, vendor dashboard |
| Vendor invoices and payments | **Implemented** (Finance) |

- **Owns:** Vendor, VendorContract, VendorServiceRate.
- **Consumes:** shipment outcomes for performance scoring.

### 3.9 Administration & Security

| Capability | Status |
|---|---|
| Users (ASP.NET Core Identity, linked to Employee and Department) | **Implemented** |
| Roles and permissions (permission claims per role) | **Implemented** |
| Department-based access (approvals filtered by approver department) | **Implemented** |
| Approval policies (data, not code) | **Implemented** – `/api/approval-policies`, overlap-checked |
| Audit logs (automatic, old/new values) | **Implemented** |
| System configuration | Partly – configuration files / user-secrets (e-mail provider, work schedule); no admin screen |

---

## 4. Master data ownership

The task requires that "a department must not duplicate another department's master data". This is the ownership rule the design follows:

| Master data | Owner | Used by (read-only, by foreign key) |
|---|---|---|
| Company, Department, JobPosition | Administration / HR | All |
| Employee | HR | Security (user ↔ employee), Operations (internal drivers) |
| Driver | HR (internal) / Vendors (external) | Operations |
| Customer, CustomerContact | Sales & CRM | Operations, Finance, BI |
| Vendor (incl. carriers) | Vendor Management | Operations, Procurement, Finance, BI |
| Warehouse | Warehouse | Operations, BI |
| ApprovalPolicy | Administration | Approvals engine |

How this is enforced in the code:

- There is **one** `Customers` table (`crm` schema) and **one** `Vendors` table (`vendor` schema). Other modules store only `CustomerId` / `VendorId`.
- An internal driver has **no** name or phone of its own; it points to the `Employee` (`DriverType.Internal` → `EmployeeId`). A database check constraint `CK_Drivers_Owner` makes sure a driver is either an employee or an external carrier driver, never both.
- Document numbers come from one numbering service (`SR-`, `QT-`, `SO-`, `SH-`, `PO-`, `INV-` …) backed by SQL Server sequences.

---

## 5. Business documents and life cycles

### 5.1 Shipment request – Implemented

`New → Quoted → (Cancelled)`

### 5.2 Quotation – Implemented

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> PendingApproval: submit (needs ≥1 line)
    Draft --> Approved: submit, no policy matches (auto-approve)
    PendingApproval --> Approved: approver approves
    PendingApproval --> Rejected: approver rejects (reason required)
    Rejected --> Draft: revise
    Approved --> ConvertedToOrder: sales order created
    Draft --> Cancelled
    ConvertedToOrder --> [*]
```

A quotation can be cancelled from any status except `ConvertedToOrder` and `Cancelled` (only the Draft arrow is drawn to keep the diagram readable).

### 5.3 Sales order – Implemented

`Confirmed → InFulfillment (shipment created) → Completed (shipment delivered)`, or `Cancelled` before fulfilment. The move to `Completed` happens automatically when the shipment is delivered (`CompleteSalesOrderWhenShipmentDelivered`).

### 5.4 Shipment – Implemented

```mermaid
stateDiagram-v2
    [*] --> Created
    Created --> AwaitingCarrier: requires external carrier
    Created --> Scheduled: driver assigned
    AwaitingCarrier --> Scheduled: carrier + driver assigned
    Scheduled --> Scheduled: re-assigned
    Scheduled --> Dispatched: dispatched from warehouse
    Dispatched --> InTransit
    Dispatched --> Delayed
    InTransit --> OutForDelivery
    InTransit --> Delayed
    Delayed --> InTransit
    Delayed --> OutForDelivery
    OutForDelivery --> Delivered: POD recorded
    OutForDelivery --> Delayed
    Created --> Cancelled
    AwaitingCarrier --> Cancelled
    Scheduled --> Cancelled
    Delivered --> [*]
    Cancelled --> [*]
```

Every transition writes a `ShipmentTracking` row (status, location, note, time), so the full history is always available.

### 5.5 Approval request – Implemented

`Pending → Approved | Rejected`. Only one pending request per document (filtered unique index).

### 5.6 Procurement, finance and warehouse documents (as implemented)

| Document | Life cycle |
|---|---|
| PurchaseRequest | `Open → Quoted → Ordered`, or `Cancelled` (not after a PO exists); back to `Quoted` when its PO is rejected or cancelled |
| PurchaseOrder | `Draft → PendingApproval → Approved / Rejected`, or `Cancelled` |
| CustomerInvoice | `Issued → PartiallyPaid → Paid`, or `Cancelled` before any payment; `Overdue` derived from the due date |
| VendorInvoice | `PendingApproval → Approved → PartiallyPaid → Paid`, or `Rejected` |
| InventoryMovement | immutable record: `Receipt` (+), `Dispatch`, `Damaged`, `Missing` (−) |
| VendorContract / CustomerContract | `Active → Terminated`; *effective* when active and today is inside the validity period |
| AttendanceRecord | `Present` / `Late` (check-in, then check-out) or `Absent` / `OnLeave` |

---

## 6. Business rules

| # | Rule | Where enforced | Status |
|---|---|---|---|
| BR-01 | A quotation must have at least one line before it can be submitted | `Quotation.Submit` | Implemented |
| BR-02 | A submitted quotation cannot be edited | `Quotation` | Implemented |
| BR-03 | Totals are always computed from lines: `Total = Subtotal + Tax` (also a DB check constraint) | `Quotation`, `CK_Quotations_Total` | Implemented |
| BR-04 | The approver is chosen by policy (document type + amount range → role, optional department) | `ApprovalWorkflow` | Implemented |
| BR-05 | A user cannot approve their own request | `ApprovalRequest.Approve` | Implemented |
| BR-06 | Rejection requires a reason; a decided request cannot be decided again | `ApprovalRequest` | Implemented |
| BR-07 | An approved quotation becomes exactly one sales order with the same values | `Quotation.ConvertToSalesOrder`, unique index on `SalesOrders.QuotationId` | Implemented |
| BR-08 | Only one active shipment per confirmed sales order | `Shipment` factory | Implemented |
| BR-09 | A shipment cannot skip life-cycle steps (state machine) | `ShipmentLifecycle` | Implemented |
| BR-10 | A shipment cannot be dispatched before a driver is assigned and an origin warehouse is allocated | `Shipment.Dispatch` | Implemented |
| BR-11 | An external-carrier shipment must be assigned an approved carrier vendor, and the driver must belong to that carrier; external drivers cannot be assigned without their carrier | `AssignShipmentCommand`, `Vendor.EnsureCanReceiveOrders` | Implemented |
| BR-11a | A quotation cannot be submitted after its validity date | `Quotation.SubmitForApproval` | Implemented |
| BR-12 | Only one active assignment per shipment; re-assignment closes the previous one | `ShipmentAssignment`, filtered unique index | Implemented |
| BR-13 | A dispatched shipment cannot be cancelled | `Shipment.Cancel` | Implemented |
| BR-14 | Delivery after the planned date is marked late (`WasLate`) for KPIs | `Shipment.ConfirmDelivery` | Implemented |
| BR-15 | Delivered shipment must have a delivery time (DB check) | `CK_Shipments_Delivered` | Implemented |
| BR-16 | Only approved vendors can be assigned or receive POs | `Vendor.EnsureCanReceiveOrders` in assignment and quotations | Implemented |
| BR-17 | A customer invoice can only be issued for a delivered shipment, once | `CustomerInvoice.IssueForDeliveredShipment`, filtered unique index | Implemented |
| BR-18 | A PO must be approved (per policy) before its carrier can be assigned to the shipment | `PurchaseOrder`, `AssignShipmentHandler` + `ICarrierPurchaseVerifier` | Implemented |
| BR-19 | Vendor invoice must match an approved PO (amount ≤ PO amount) | `VendorInvoice.Receive`, one active invoice per PO | Implemented |
| BR-20 | Credit limit: new orders blocked if outstanding AR > customer credit limit | Sales + Finance | Planned (credit limit stored, AR available) |
| BR-21 | Stock can never go negative; goods leave only for the owning customer's shipment, from the warehouse it leaves from | `InventoryItem.DispatchFor`, CK `QuantityOnHand ≥ 0`, row version | Implemented |
| BR-22 | A warehouse cannot receive goods beyond its capacity | `Warehouse.EnsureCanStore` | Implemented |
| BR-23 | Two active approval policies of the same document type must not overlap | `ApprovalPolicy.Overlaps` | Implemented |
| BR-24 | Only active employees check in; one attendance record per employee and day | `AttendanceRecord.CheckIn`, unique index | Implemented |
| BR-25 | Vendor contract: one rate per route; carrier quotations use the effective contract rate first | `VendorContract.AddRate`, `CarrierContractRates` | Implemented |

---

## 7. Roles and responsibilities

Ten business roles are seeded, one demo user each (`<first>.<last>@nileexpress.test`, password `Passw0rd!`).

| Role | Department | Main responsibilities | Demo user |
|---|---|---|---|
| GeneralManager | Management | Approves large quotations/POs, sees everything read-only, executive dashboard | karim.fathy |
| SalesManager | Sales | Approves quotations < 50K, manages customers | mona.adel |
| SalesAgent | Sales | Customers, requests, quotations | omar.saeed |
| OperationsManager | Operations | Approves POs < 20K, warehouse write | hany.mostafa |
| OperationsAgent | Operations | Shipments, assignment, tracking | sara.nabil |
| WarehouseClerk | Warehouse | Dispatch, stock movements | youssef.ali |
| ProcurementOfficer | Procurement | Purchase requests/orders, vendor registration | dina.samir |
| FinanceOfficer | Finance | Invoices, payments, vendor-invoice approval | ahmed.gamal |
| HrOfficer | HR | Employees, drivers | nour.hassan |
| Admin | Administration | Users, roles, policies, all permissions | tarek.ibrahim |

The full permission matrix is in `ERP_Architecture.md` section 6.

---

## 8. Department KPIs

| Department | KPI | Formula | Data source |
|---|---|---|---|
| Management | Estimated profit | Σ invoiced revenue − Σ shipment costs | Finance |
| Sales | Quotation win rate | converted quotations ÷ submitted quotations | `sales.Quotations` |
| Sales | Approval cycle time | avg(decided − requested) | `approval.ApprovalRequests` |
| Operations | On-time delivery % | delivered with `DeliveredAtUtc ≤ PlannedDeliveryDate` ÷ delivered | `ops.Shipments` |
| Operations | Average delivery time | avg(DeliveredAt − DispatchedAt) | `ops.Shipments` |
| Warehouse | Utilisation % | used capacity ÷ total capacity | Warehouse (planned) |
| Procurement | Avg. carrier cost per shipment | Σ PO amount ÷ shipments | Procurement (planned) |
| Finance | DSO (days sales outstanding) | AR ÷ revenue × days | Finance (planned) |
| Vendors | Carrier on-time % / delays | per carrier, from assignments + deliveries | `ops.*` |
| HR | Driver utilisation | assigned days ÷ available days | `ops.ShipmentAssignments` |

---

## 9. Prototype scope

| Area | Implemented | Simulated (mock adapter) | Planned |
|---|---|---|---|
| Auth & RBAC | JWT, Identity, permission policies | – | refresh tokens |
| Organization / HR | departments, positions, employees (hire/transfer/leave/terminate), drivers, attendance | – | payroll |
| Sales & CRM | customers, contacts, requests, quotations, sales orders, contracts, communication history | – | applying contract discounts automatically to quotations |
| Approvals | policy engine, approve/reject, history, policy administration | – | multi-level approval chains |
| Operations | shipments, life cycle, assignment, dispatch, delay, delivery | – | document upload, live GPS tracking |
| Vendors | registration, approval, blocking, external drivers, contracts and rates, performance, evaluations | – | – |
| Warehouse | warehouses, receipts, dispatch, damage/missing, availability, utilisation | – | transfers between warehouses |
| Procurement | purchase requests, quotations, POs, approvals, automatic quote collection | carrier rate API (`MockCarrierGateway`) | – |
| Finance | customer and vendor invoices, payments, expenses, profitability, AR/AP | – | payment gateway, general ledger |
| Notifications | event handlers, queue, retrying worker | e-mail (`LoggingEmailSender`; SMTP adapter available) | SignalR live updates |
| BI | four dashboards, filters, drill-down, Excel/PDF export | – | scheduled report e-mails |
| Audit | automatic audit log + query endpoint | – | – |

Remaining work: the Angular frontend, the "Planned" column above, and production hardening (see `ERP_Architecture.md`, scalability).
