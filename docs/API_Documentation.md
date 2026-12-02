# API Documentation

> ShipmentERP REST API, version v1. Date: 1 December 2026.
> This document lists the endpoints that **exist in the current code** (about 120 endpoints + health check) for every department: Sales & CRM, Operations, Warehouse, Procurement, Finance, HR, Vendors, Approvals, Notifications, BI and Administration. The live, always-current contract is the Swagger UI at `/swagger` (Development).

### Contents

1. [Conventions](#1-conventions)
2. [Authentication](#2-authentication)
3. [Errors](#3-errors)
4. [Endpoints by module](#4-endpoints-by-module)
5. [End-to-end walkthrough (request → delivery)](#5-end-to-end-walkthrough)
6. [API testing collection](#6-api-testing-collection)
7. [Simulated integrations](#7-simulated-integrations)

---

## 1. Conventions

| Item | Convention |
|---|---|
| Base URL (dev) | `https://localhost:7204` or `http://localhost:5038` |
| Format | JSON, `camelCase`; enums as **strings** (`"InTransit"`, `"Freight"`) |
| IDs | GUIDs; documents also have human numbers (`QT-2026-000001`) |
| Dates | `DateOnly` as `"2026-12-05"`, timestamps UTC ISO-8601 |
| Paging | `?page=1&pageSize=20` (max 100) → `{ items, page, pageSize, totalCount, totalPages }` |
| Create responses | `201 Created` + `Location` header (customers, quotations, shipments) or `200` with `{ id, number }` |
| Commands with no result | `204 No Content` or `200` with empty body |
| Security | every endpoint needs a valid JWT except `POST /api/auth/login` and `GET /health`; each endpoint additionally needs the permission shown |

---

## 2. Authentication

### `POST /api/auth/login` (anonymous)

```json
{ "email": "omar.saeed@nileexpress.test", "password": "Passw0rd!" }
```

Response `200`:

```json
{
  "accessToken": "eyJhbGciOi...",
  "expiresAtUtc": "2026-12-01T21:00:00Z",
  "userId": "…",
  "email": "omar.saeed@nileexpress.test",
  "fullName": "Omar Saeed",
  "departmentId": "…",
  "roles": ["SalesAgent"],
  "permissions": ["customers.read", "customers.write", "sales.read", "sales.write", "shipments.read"]
}
```

Send the token on every call: `Authorization: Bearer <accessToken>`. Wrong credentials or a locked account → `401`.

Demo users (password `Passw0rd!`): `karim.fathy` (GeneralManager), `mona.adel` (SalesManager), `omar.saeed` (SalesAgent), `hany.mostafa` (OperationsManager), `sara.nabil` (OperationsAgent), `youssef.ali` (WarehouseClerk), `dina.samir` (ProcurementOfficer), `ahmed.gamal` (FinanceOfficer), `nour.hassan` (HrOfficer), `tarek.ibrahim` (Admin) – all `@nileexpress.test`.

---

## 3. Errors

All errors are RFC 7807 `application/problem+json` and include `traceId`.

| Status | When | Example body |
|---|---|---|
| 400 | FluentValidation failed | `{ "title": "Validation failed", "errors": { "Reason": ["'Reason' must not be empty."] } }` |
| 401 | missing/invalid token, wrong login | `{ "title": "Authentication failed" }` |
| 403 | missing permission, or business-level access denied (wrong role/department for an approval) | `{ "title": "Forbidden", "detail": "This approval requires the role 'GeneralManager'.", "code": "Access.WrongApproverRole" }` |
| 404 | record not found | `{ "title": "Not found", "detail": "<entity> <id> was not found" }` |
| 422 | business rule violated | `{ "title": "Business rule violated", "detail": "Shipment cannot move from Created to Delivered.", "code": "Shipment.InvalidTransition" }` |
| 500 | unexpected error (details only in logs) | `{ "title": "An unexpected error occurred", "traceId": "…" }` |

Error codes are built from the entity and rule name (`<Entity>.<Rule>`), defined once in the `*Errors` classes of the domain (`ShipmentErrors`, `QuotationErrors`, …). Common codes:

| Area | Codes |
|---|---|
| Quotation | `Quotation.NoLines`, `Quotation.Expired`, `Quotation.NotEditable`, `Quotation.InvalidStatus`, `Quotation.LineNotFound` |
| Sales order / request | `SalesOrder.QuotationNotApproved`, `SalesOrder.InvalidStatus`, `ShipmentRequest.SameRoute`, `ShipmentRequest.ContactMismatch`, `ShipmentRequest.Cancelled` |
| Approval | `ApprovalRequest.SelfApproval`, `ApprovalRequest.AlreadyDecided`, `ApprovalPolicy.InvalidAmountRange` |
| Shipment | `Shipment.OrderNotConfirmed`, `Shipment.InvalidDates`, `Shipment.InvalidTransition`, `Shipment.NotAssigned`, `Shipment.NoWarehouse`, `Shipment.WarehouseAfterDispatch`, `Shipment.CarrierRequired`, `Shipment.ExternalDriverNeedsCarrier`, `Shipment.NotACarrier`, `Shipment.DriverNotFromCarrier`, `Shipment.UnsupportedStatus` |
| Master data | `Customer.DuplicateCode`, `Customer.DuplicateContact`, `Customer.Inactive`, `Vendor.DuplicateCode`, `Vendor.NotApproved`, `Driver.NotAvailable`, `Driver.LicenseExpired` |
| Access (403) | `Access.AuthenticationRequired`, `Access.WrongApproverRole`, `Access.WrongApproverDepartment` |
| Input (422 from domain guards) | `Validation.<Entity>.<Field>`, e.g. `Validation.Customer.Email`, `Validation.CustomerContact.FullName` |

---

## 4. Endpoints by module

### 4.1 Auth & administration

| Method | Path | Permission | Description |
|---|---|---|---|
| POST | `/api/auth/login` | anonymous | get JWT |
| GET | `/api/auth/me` | authenticated | current user id, name, department, roles, permissions |
| GET | `/api/auth/users` | `admin.users` | list users |
| GET | `/api/audit-logs` | `audit.read` | audit trail. Query: `entityName`, `entityId`, `userName`, `fromUtc`, `toUtc`, `page`, `pageSize` (default 50) |
| GET | `/health` | anonymous | ASP.NET Core health check, plain text `Healthy` |

### 4.2 Organization & HR

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/departments` | authenticated | departments with employee count |
| GET | `/api/employees` | `hr.read` | employees. Query: `departmentId` |
| GET | `/api/drivers` | `shipments.read` | drivers (internal + external). Query: `availableOnly`, `carrierVendorId` |

### 4.3 Customers (CRM)

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/customers` | `customers.read` | paged list. Query: `search`, `isActive`, `page`, `pageSize` |
| GET | `/api/customers/{id}` | `customers.read` | details, contacts and activity counts (requests, quotations, orders, shipments) |
| POST | `/api/customers` | `customers.write` | create (see body below) → 201 |
| PUT | `/api/customers/{id}` | `customers.write` | update name, e-mail, phone, billing address → 204 |
| POST | `/api/customers/{id}/contacts` | `customers.write` | add contact |
| POST | `/api/customers/{id}/activate` · `/deactivate` | `customers.write` | toggle active → 204 |

```json
POST /api/customers
{
  "code": "C-1005",
  "name": "Suez Steel",
  "email": "logistics@suezsteel.test",
  "phone": "+20 62 300 1000",
  "taxNumber": "EG-200-555-005",
  "billingAddress": { "line1": "Ataka Industrial Zone", "city": "Suez", "country": "Egypt", "postalCode": null },
  "creditLimit": 400000,
  "paymentTermsDays": 30,
  "contacts": [ { "fullName": "Adel Fawzy", "email": "adel.fawzy@suezsteel.test", "phone": null, "jobTitle": "Logistics Manager", "isPrimary": true } ]
}
→ 201 { "id": "…", "number": null }
```

### 4.4 Sales

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/shipment-requests` | `sales.read` | paged. Query: `customerId`, `status` |
| POST | `/api/shipment-requests` | `sales.write` | **step 1** – customer request |
| GET | `/api/quotations` | `sales.read` | paged. Query: `customerId`, `status` |
| GET | `/api/quotations/{id}` | `sales.read` | details with lines and totals |
| POST | `/api/quotations` | `sales.write` | **step 2a** – create for a request (lines optional) → 201 |
| POST | `/api/quotations/{id}/lines` | `sales.write` | add line → line id |
| DELETE | `/api/quotations/{id}/lines/{lineId}` | `sales.write` | remove line (Draft only) |
| POST | `/api/quotations/{id}/submit` | `sales.write` | **step 2b** – submit for approval → `{ status, approvalRequestId, requiredRole, autoApproved }` |
| POST | `/api/quotations/{id}/revise` | `sales.write` | Rejected → Draft |
| POST | `/api/quotations/{id}/convert-to-order` | `sales.write` | manual fallback for step 3 (normally automatic on approval) |
| GET | `/api/sales-orders` | `sales.read` | paged. Query: `customerId`, `status` |
| GET | `/api/sales-orders/{id}` | `sales.read` | order with totals and linked shipment |
| POST | `/api/sales-orders/{id}/cancel` | `sales.write` | `{ "reason": "…" }` |

```json
POST /api/shipment-requests
{
  "customerId": "<Delta Electronics id>",
  "customerContactId": null,
  "origin":      { "line1": "90 Street, Fifth Settlement", "city": "New Cairo", "country": "Egypt", "postalCode": null },
  "destination": { "line1": "Port Said East Port", "city": "Port Said", "country": "Egypt", "postalCode": null },
  "cargo": { "description": "LED TV panels, palletised", "weightKg": 4200, "volumeCbm": 28, "pieces": 14 },
  "requestedPickupDate": "2026-12-05",
  "notes": "Fragile – no stacking"
}
→ 200 { "id": "…", "number": "SR-2026-000001" }

POST /api/quotations
{
  "shipmentRequestId": "…",
  "currency": "EGP",
  "validUntil": "2026-12-15",
  "taxRate": 0.14,
  "lines": [
    { "chargeType": "Freight",   "description": "Truck New Cairo → Port Said", "quantity": 1, "unitPrice": 18000 },
    { "chargeType": "Handling",  "description": "Loading & unloading",         "quantity": 14, "unitPrice": 150 },
    { "chargeType": "Insurance", "description": "Cargo insurance 0.5%",         "quantity": 1, "unitPrice": 2500 }
  ]
}
→ 201 { "id": "…", "number": "QT-2026-000001" }

POST /api/quotations/{id}/submit
→ 200 { "status": "PendingApproval", "approvalRequestId": "…", "requiredRole": "SalesManager", "autoApproved": false }
```

### 4.5 Approvals

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/approvals/pending` | `approvals.decide` | pending requests the current user may decide (by role and department) |
| GET | `/api/approvals` | `approvals.read` | overview. Query: `status`, `documentType` |
| GET | `/api/approvals/{id}` | `approvals.read` | request + history |
| POST | `/api/approvals/{id}/approve` | `approvals.decide` | `{ "comment": "ok" }` → `"Approved"` |
| POST | `/api/approvals/{id}/reject` | `approvals.decide` | `{ "comment": "margin too low" }` (required) → `"Rejected"` |

Server-side checks on approve/reject: user has the `RequiredRole`, belongs to `ApproverDepartmentId` if set, is not the requester, request still `Pending`.

### 4.6 Shipments (Operations)

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/shipments` | `shipments.read` | paged. Query: `status`, `customerId`, `carrierVendorId`, `search`, `delayedOnly` |
| GET | `/api/shipments/{id}` | `shipments.read` | details, `isLate`, `allowedNextStatuses`, tracking timeline, assignment history |
| POST | `/api/shipments` | `shipments.write` | **step 4** – `{ salesOrderId, plannedPickupDate?, plannedDeliveryDate }` → 201 |
| POST | `/api/shipments/{id}/require-external-carrier` | `shipments.write` | `{ reason }` → status AwaitingCarrier (**step 6 trigger**) |
| POST | `/api/shipments/{id}/assign` | `shipments.write` | **step 9** – `{ carrierVendorId?, driverId, vehiclePlate? }` → Scheduled |
| POST | `/api/shipments/{id}/dispatch` | `shipments.write` | **step 10** – `{ warehouseId, location? }` → Dispatched |
| POST | `/api/shipments/{id}/status` | `shipments.write` | **step 11** – `{ status: "InTransit" \| "OutForDelivery", location?, note? }` |
| POST | `/api/shipments/{id}/delay` | `shipments.write` | `{ reason, location?, newPlannedDeliveryDate? }` → Delayed |
| POST | `/api/shipments/{id}/deliver` | `shipments.write` | **step 13** – `{ receivedByName, proofOfDeliveryReference?, location? }` → Delivered |
| POST | `/api/shipments/{id}/cancel` | `shipments.write` | `{ reason }` (not after dispatch) |

`warehouseId` is a foreign key to `wh.Warehouses`; an unknown or inactive warehouse returns `422 Warehouse.Unavailable`. This endpoint is for dispatch **without stored goods** (cross-dock). Stored goods are dispatched through `POST /api/warehouses/{id}/dispatches` (§4.11), which records the stock movements and dispatches the shipment in one transaction.

### 4.7 Procurement

Purchase requests are **opened automatically** when Operations calls `require-external-carrier` (event `ShipmentRequiresExternalCarrier`). Only approved carrier vendors can quote.

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/purchase-requests` | `procurement.read` | paged. Query: `shipmentId`, `status` |
| GET | `/api/purchase-requests/{id}` | `procurement.read` | request, carrier quotations (cheapest first) and the active purchase order |
| POST | `/api/purchase-requests/{id}/quotations` | `procurement.write` | **step 6** – `{ vendorId, amount, currency, transitDays, validUntil, notes? }` → quotation id |
| POST | `/api/purchase-requests/{id}/quotations/{quotationId}/select` | `procurement.write` | **step 7** – selects the winner and creates a draft PO → `{ id, number: "PO-…" }` |
| POST | `/api/purchase-requests/{id}/cancel` | `procurement.write` | `{ reason }` (not after a PO exists) |
| GET | `/api/purchase-orders` | `procurement.read` | paged. Query: `vendorId`, `shipmentId`, `status`; includes pending approver role |
| GET | `/api/purchase-orders/{id}` | `procurement.read` | one order |
| POST | `/api/purchase-orders/{id}/submit` | `procurement.write` | **step 8** – `{ status, approvalRequestId, requiredRole, autoApproved }`; `< 20,000` → OperationsManager (OPS), `≥ 20,000` → GeneralManager |
| POST | `/api/purchase-orders/{id}/cancel` | `procurement.write` | `{ reason }`; the purchase request goes back to `Quoted` |

Approving/rejecting a PO uses the normal approval endpoints (`/api/approvals/{id}/approve|reject`). A rejected or cancelled PO re-opens the purchase request so another quotation can be selected.

### 4.8 Vendors

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/vendors` | `vendors.read` | list. Query: `type`, `status`, `search` |
| POST | `/api/vendors` | `vendors.write` | register `{ code, name, type, email, phone?, taxNumber?, address }` → PendingApproval |
| POST | `/api/vendors/{id}/approve` | `vendors.approve` | → Approved |
| POST | `/api/vendors/{id}/block` | `vendors.approve` | `{ reason }` → Blocked |
| GET | `/api/vendors/{id}/performance` | `vendors.read` | shipments, deliveries, late deliveries, on-time rate, current delays, confirmed and accrued cost, quality score. Query: `from`, `to`. Same figures as the vendor dashboard |
| GET | `/api/vendor-contracts` | `vendors.read` | contracts with their route rates. Query: `vendorId`, `status`; `isEffective` is computed for today |
| GET | `/api/vendor-contracts/{id}` | `vendors.read` | one contract |
| POST | `/api/vendor-contracts` | `vendors.write` | `{ vendorId, number, startDate, endDate, paymentTermsDays, currency, rates: [{ originCity, destinationCity, ratePerKg, minimumCharge, transitDays }] }` |
| POST | `/api/vendor-contracts/{id}/rates` | `vendors.write` | add one route rate (one rate per route per contract) |
| POST | `/api/vendor-contracts/{id}/terminate` | `vendors.write` | `{ reason }` |
| GET | `/api/vendor-evaluations` | `vendors.read` | paged. Query: `vendorId`, `from`, `to`; `overallScore` = average of the three scores |
| POST | `/api/vendor-evaluations` | `procurement.write` | `{ vendorId, purchaseOrderId?, onTimeScore, qualityScore, communicationScore, comment? }` (scores 1–5; a PO is evaluated once and must be Approved) |

`POST /api/purchase-requests/{id}/request-quotes` (`procurement.write`) collects carrier prices automatically: carriers with an **effective contract covering the route** quote their agreed price (`max(ratePerKg × weight, minimumCharge)`, note "Agreed rate from vendor contract …"); the other approved carriers are asked through the carrier rate API (mock adapter). Response `{ quotationsAdded }`.

### 4.9 Finance

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/customer-invoices` | `finance.read` | paged. Query: `customerId`, `shipmentId`, `status`, `overdueOnly`. **Step 14**: issued automatically when a shipment is delivered (one active invoice per shipment) |
| GET | `/api/customer-invoices/{id}` | `finance.read` | one invoice (`outstanding`, `isOverdue`) |
| POST | `/api/customer-invoices/{id}/payments` | `finance.write` | `{ amount, currency, method, paidOn, reference? }` → Issued → PartiallyPaid → Paid |
| POST | `/api/customer-invoices/{id}/cancel` | `finance.write` | `{ reason }` (not after a payment) |
| GET | `/api/vendor-invoices` | `finance.read` | paged. Query: `vendorId`, `status` |
| GET | `/api/vendor-invoices/{id}` | `finance.read` | one vendor invoice |
| POST | `/api/vendor-invoices` | `procurement.write` | **step 15** – Procurement records the carrier bill against an **approved** PO (amount ≤ PO); starts the `VendorInvoice` approval (FinanceOfficer). Returns `{ id, number, status, approvalRequestId, requiredRole, autoApproved }` |
| POST | `/api/vendor-invoices/{id}/payments` | `finance.write` | pay an approved vendor invoice |
| GET | `/api/payments` | `finance.read` | paged. Query: `direction` (Incoming/Outgoing), `from`, `to` |
| GET | `/api/expenses` | `finance.read` | paged. Query: `shipmentId`, `category` |
| POST | `/api/expenses` | `finance.write` | `{ shipmentId?, vendorId?, category, description, amount, currency, incurredOn }` |
| GET | `/api/shipments/{id}/profitability` | `finance.read` | **step 16 / ERP-10** – revenue (invoice subtotal, or order value before invoicing), carrier cost (confirmed vendor invoices + approved, not yet invoiced POs), expenses, profit, margin, `isEstimate` |

Segregation of duties: Procurement records vendor invoices, Finance approves (policy "Vendor invoices" → FinanceOfficer) and pays them. The self-approval check prevents the recorder from approving their own invoice.

### 4.10 Notifications

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/notifications` | `audit.read` | paged log of e-mails. Query: `customerId`, `relatedEntityId`, `status`, `topic` |

Notifications are created by event handlers (shipment dispatched/in transit/out for delivery, delivered, delayed; approval requested; invoice issued), stored in `ntf.Notifications` (one per event and recipient, idempotent) and sent by a background worker through `IEmailSender` with up to 5 attempts.

### 4.11 Warehouse & Inventory

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/warehouses` | `warehouse.read` | capacity, used and free m³, utilisation. Query: `isActive` |
| POST | `/api/warehouses` | `warehouse.write` | `{ code, name, address, capacityCbm, providerVendorId? }` (rented warehouses reference an approved warehouse-provider vendor) |
| POST | `/api/warehouses/{id}/activate` · `/deactivate` | `warehouse.write` | an inactive warehouse accepts no goods and no dispatch |
| GET | `/api/warehouses/{id}/availability` | `warehouse.read` | **step 5** – stock per customer/SKU and free capacity. Query: `customerId`, `inStockOnly` |
| POST | `/api/warehouses/{id}/receipts` | `warehouse.write` | incoming goods `{ customerId, sku, description, volumePerUnitCbm, quantity, reference? }`; refused beyond capacity |
| POST | `/api/warehouses/{id}/dispatches` | `warehouse.write` | **step 10 / ERP-05** – `{ shipmentId, lines: [{ inventoryItemId, quantity }], location? }`: one outgoing movement per line (only the shipment customer's goods, stored in this warehouse) and the shipment becomes Dispatched, in one transaction |
| POST | `/api/inventory-items/{id}/losses` | `warehouse.write` | damaged or missing goods `{ type: "Damaged" \| "Missing", quantity, reason }` |
| GET | `/api/inventory-movements` | `warehouse.read` | paged history. Query: `warehouseId`, `inventoryItemId`, `shipmentId`, `type`, `fromUtc`, `toUtc` |

Stock can never go negative (domain rule + check constraint) and concurrent changes of the same stock line are rejected with `409 Concurrency conflict` (row version).

### 4.12 BI & dashboards

All dashboards accept the same filter: `from`, `to` (business dates), `departmentId` (approval overview), `customerId`, `vendorId`, `status`, `destination` (city).

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/dashboards/executive` | `dashboard.executive` | shipment KPIs, profit and loss, receivables, payables, approval overview, department KPIs |
| GET | `/api/dashboards/operations` | `reports.read` | shipments by status, delivery performance, delays by carrier, volume by destination, warehouse utilisation |
| GET | `/api/dashboards/finance` | `finance.read` | P&L, revenue/expenses/profit by month, receivables aging, payables, revenue by customer, expenses by category |
| GET | `/api/dashboards/vendors` | `reports.read` | per carrier: shipments, on-time rate, delays, costs, quality score |
| GET | `/api/dashboards/shipments` | `reports.read` | **drill-down**: the shipments behind a figure. Query: the filter + `metric` (All, InProgress, Delivered, Delayed, Cancelled), `page`, `pageSize`; rows include revenue and carrier cost |
| GET | `/api/dashboards/{executive\|operations\|finance\|vendors}/export` | as the dashboard | `?format=Excel\|Pdf` + filter → file download with the same figures |

### 4.13 HR

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/departments` · `/api/employees` · `/api/drivers` | as in §4.2 | lists |
| POST | `/api/departments` | `hr.write` | `{ code, name }` |
| PUT | `/api/departments/{id}` | `hr.write` | `{ name, isActive }` |
| GET / POST | `/api/job-positions` | `hr.read` / `hr.write` | list (query `departmentId`) / create `{ departmentId, title }` |
| GET | `/api/employees/{id}` | `hr.read` | details, driver record, recent shipment assignments |
| POST | `/api/employees` | `hr.write` | hire `{ employeeNumber, firstName, lastName, email, phone?, departmentId, jobPositionId, hireDate, driverLicense? }` (a driver licence creates the internal driver record too) |
| POST | `/api/employees/{id}/transfer` | `hr.write` | `{ departmentId, jobPositionId }` (position must belong to the department) |
| POST | `/api/employees/{id}/employment-status` | `hr.write` | `{ status: "OnLeave" \| "Active" \| "Terminated" }`; a driver on leave or terminated is made unavailable |
| POST | `/api/drivers` | `hr.write` | internal `{ employeeId, licenseNumber, licenseExpiry }` or external `{ carrierVendorId, externalName, externalPhone?, … }` |
| POST | `/api/drivers/{id}/license` | `hr.write` | renew `{ licenseNumber, licenseExpiry }` |
| POST | `/api/attendance/check-in` · `/check-out` | `hr.write` | `{ employeeId }`; a check-in after shift start + grace (config `WorkSchedule`) is **Late** |
| POST | `/api/attendance/absences` | `hr.write` | `{ employeeId, workDate, status: "Absent" \| "OnLeave", note? }` |
| GET | `/api/attendance` | `hr.read` | paged records. Query: `employeeId`, `departmentId`, `from`, `to`, `status` |
| GET | `/api/attendance/overview` | `hr.read` | per employee: present, late, absent, on leave, worked hours, attendance rate (default last 30 days) |

### 4.14 Customer contracts and communication history

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/customer-contracts` | `customers.read` | Query: `customerId`, `status`; `isEffective` for today |
| POST | `/api/customer-contracts` | `customers.write` | `{ customerId, number, startDate, endDate, discountRate (0–0.5), terms? }`; active contracts of a customer must not overlap |
| POST | `/api/customer-contracts/{id}/terminate` | `customers.write` | `{ reason }` |
| POST | `/api/customer-interactions` | `customers.write` | log a call/e-mail/meeting `{ customerId, contactId?, channel, direction, subject, notes?, occurredAtUtc? }` |
| GET | `/api/customers/{id}/communication-history` | `customers.read` | logged interactions + notifications the system sent, newest first. Query: `take` |

### 4.15 Administration – approval policies

| Method | Path | Permission | Description |
|---|---|---|---|
| GET | `/api/approval-policies` | `approvals.read` | Query: `documentType`, `isActive` |
| POST | `/api/approval-policies` | `approvals.policies.manage` | `{ name, documentType, minAmount, maxAmount?, requiredRole, approverDepartmentId? }` |
| PUT | `/api/approval-policies/{id}` | `approvals.policies.manage` | `{ name, minAmount, maxAmount?, requiredRole, approverDepartmentId?, isActive }` |

The role must exist, the department must exist and two **active** policies of the same document type may not have overlapping amount ranges (`422 ApprovalPolicy.Overlapping`). Requests already waiting keep their approver; changes apply to new submissions.

---

## 5. End-to-end walkthrough

Uses the seeded data. Each step names the user to log in as.

| # | User | Call | Expected result |
|---|---|---|---|
| 1 | omar.saeed | `GET /api/customers?search=Delta` → take id | customer C-1001 |
| 2 | omar.saeed | `POST /api/shipment-requests` | `SR-2026-…` |
| 3 | omar.saeed | `POST /api/quotations` (3 lines: subtotal 22,600 + 14 % VAT 3,164 = 25,764 EGP) | `QT-…` Draft |
| 4 | omar.saeed | `POST /api/quotations/{id}/submit` | PendingApproval, requiredRole `SalesManager` (total < 50K) |
| 5 | mona.adel | `GET /api/approvals/pending` → `POST /api/approvals/{id}/approve` | `"Approved"` |
| 6 | omar.saeed | wait ~2 s, `GET /api/sales-orders?customerId=…` | `SO-…` Confirmed, same totals as the quotation |
| 7 | sara.nabil | `POST /api/shipments { salesOrderId, plannedDeliveryDate }` | `SH-…` Created; order → InFulfillment |
| 8 | sara.nabil | `GET /api/drivers?availableOnly=true` → `POST /api/shipments/{id}/assign` with an internal driver | Scheduled |
| 9 | youssef.ali | `GET /api/warehouses/{id}/availability?customerId=…` → `POST /api/warehouses/{id}/dispatches { shipmentId, lines }` | outgoing movements recorded, shipment Dispatched |
| 10 | sara.nabil | `POST /status {InTransit}`, then `{OutForDelivery}` | tracking rows added |
| 11 | sara.nabil | `POST /api/shipments/{id}/deliver { receivedByName: "Rania Farouk" }` | Delivered, `isLate` computed |
| 12 | ahmed.gamal | wait ~2 s, `GET /api/customer-invoices?shipmentId={id}` | `INV-…` Issued automatically; the customer got invoice and delivery e-mails (`GET /api/notifications?relatedEntityId={id}`) |
| 13 | ahmed.gamal | `POST /api/customer-invoices/{id}/payments` | PartiallyPaid / Paid |
| 14 | karim.fathy | `GET /api/shipments/{id}/profitability`, `GET /api/dashboards/executive` | revenue, cost, profit; the dashboard includes the new shipment |
| 15 | karim.fathy | `GET /api/audit-logs?entityName=Shipment&entityId={id}` | full change history |

External-carrier variant (steps 6–9): after step 7 call `require-external-carrier` (sara.nabil) → a purchase request `PR-…` is opened automatically. As dina.samir: add quotations from FastLane Trucking and Sinai Freight, select one, submit the PO (e.g. 18,000 EGP → OperationsManager). As hany.mostafa approve it. As sara.nabil assign with `carrierVendorId` = the selected carrier and its driver (Hassan Mahmoud for FastLane). After delivery, dina.samir records the carrier's bill (`POST /api/vendor-invoices`), ahmed.gamal approves it in `/api/approvals/pending` and pays it (`POST /api/vendor-invoices/{id}/payments`); the cost moves from "accrued" to "confirmed" in the profitability and dashboards. Assigning a carrier **without** an approved PO returns `422 Shipment.CarrierNotOrdered`; a quotation from Delta Haulage (still pending approval as a vendor) returns `422 Vendor.NotApproved`.

Rejection variant (ERP-12): make a quotation > 50,000 EGP → required role `GeneralManager`; log in as karim.fathy and reject with a comment → quotation `Rejected`; `convert-to-order` returns `422`; `revise` returns it to Draft.

Authorization check (ERP-11): as omar.saeed call `GET /api/audit-logs` → `403`.

---

## 6. API testing collection

`docs/ShipmentERP.postman_collection.json` contains the walkthrough above as ordered requests (61 requests in 10 folders: login, sales, approval, operations, management & security, warehouse, finance, vendors & procurement, BI dashboards, HR/CRM/administration):

- collection variables `baseUrl`, `password` and one token variable per role;
- a **Login** folder that stores each role's token automatically (test script);
- requests that save created ids (`requestId`, `quotationId`, `approvalId`, `salesOrderId`, `shipmentId`) into variables for the next request;
- basic test assertions on status codes and returned statuses.

Import it in Postman (or run with `newman run docs/ShipmentERP.postman_collection.json`) with the API running in Development.

---

## 7. Simulated integrations

| Integration | Port (Application) | Adapter in the prototype | What changes for a real provider |
|---|---|---|---|
| E-mail | `IEmailSender` | `LoggingEmailSender` (`Integrations:Email:Provider = Mock`, writes to the log) or `SmtpEmailSender` (`Smtp`) | set the provider to `Smtp` and the host/credentials (user-secrets), or add e.g. a SendGrid adapter class; no business code changes |
| Carrier rates | `ICarrierGateway` | `MockCarrierGateway` (deterministic prices per carrier and route) | implement the carrier's HTTP API in a new adapter (`HttpClient` + Polly retry), register it instead of the mock |
| Vendor contract prices | `ICarrierContractRates` | real implementation over `vendor.VendorContracts` | – |
| Report export | `IReportExporter` | `ExcelReportExporter` (ClosedXML), `PdfReportExporter` (QuestPDF) | a new format is a new exporter class |

Adding a new carrier provider (ERP-15) means a new `ICarrierGateway` implementation and one DI line; `RequestCarrierQuotes` and the procurement workflow stay unchanged.
