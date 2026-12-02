# API Documentation

> ShipmentERP REST API, version v1. Date: 1 December 2026.
> This document lists the endpoints that **exist in the current code** (55 endpoints + health check). Planned module endpoints are listed at the end. The live, always-current contract is the Swagger UI at `/swagger` (Development).

### Contents

1. [Conventions](#1-conventions)
2. [Authentication](#2-authentication)
3. [Errors](#3-errors)
4. [Endpoints by module](#4-endpoints-by-module)
5. [End-to-end walkthrough (request → delivery)](#5-end-to-end-walkthrough)
6. [API testing collection](#6-api-testing-collection)
7. [Planned endpoints](#7-planned-endpoints)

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

Note: the Warehouse module is planned, so `warehouseId` is currently stored without a foreign key; any GUID is accepted in the prototype.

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
| 9 | sara.nabil | `POST /api/shipments/{id}/dispatch { warehouseId }` | Dispatched |
| 10 | sara.nabil | `POST /status {InTransit}`, then `{OutForDelivery}` | tracking rows added |
| 11 | sara.nabil | `POST /api/shipments/{id}/deliver { receivedByName: "Rania Farouk" }` | Delivered, `isLate` computed |
| 12 | karim.fathy | `GET /api/audit-logs?entityName=Shipment&entityId={id}` | full change history |

External-carrier variant (steps 6–9): after step 7 call `require-external-carrier` (sara.nabil) → a purchase request `PR-…` is opened automatically. As dina.samir: add quotations from FastLane Trucking and Sinai Freight, select one, submit the PO (e.g. 18,000 EGP → OperationsManager). As hany.mostafa approve it. As sara.nabil assign with `carrierVendorId` = the selected carrier and its driver (Hassan Mahmoud for FastLane). Assigning a carrier **without** an approved PO returns `422 Shipment.CarrierNotOrdered`; a quotation from Delta Haulage (still pending approval as a vendor) returns `422 Vendor.NotApproved`.

Rejection variant (ERP-12): make a quotation > 50,000 EGP → required role `GeneralManager`; log in as karim.fathy and reject with a comment → quotation `Rejected`; `convert-to-order` returns `422`; `revise` returns it to Draft.

Authorization check (ERP-11): as omar.saeed call `GET /api/audit-logs` → `403`.

---

## 6. API testing collection

`docs/ShipmentERP.postman_collection.json` contains the walkthrough above as ordered requests:

- collection variables `baseUrl`, `password` and one token variable per role;
- a **Login** folder that stores each role's token automatically (test script);
- requests that save created ids (`requestId`, `quotationId`, `approvalId`, `salesOrderId`, `shipmentId`) into variables for the next request;
- basic test assertions on status codes and returned statuses.

Import it in Postman (or run with `newman run docs/ShipmentERP.postman_collection.json`) with the API running in Development.

---

## 7. Planned endpoints

| Module | Endpoints |
|---|---|
| Warehouse | `GET/POST /api/warehouses`, `GET /api/warehouses/{id}/stock`, `POST /api/inventory/movements`, `POST /api/inventory/damage-reports` |
| Finance | `GET /api/customer-invoices`, `POST /api/customer-invoices/{id}/issue`, `GET/POST /api/vendor-invoices`, `POST /api/payments`, `GET/POST /api/expenses` |
| Vendors | `GET/POST /api/vendors/{id}/contracts`, `GET /api/vendors/{id}/performance` |
| Approvals | `GET/POST/PUT /api/approval-policies` (`approvals.policies.manage`) |
| Notifications | `GET /api/notifications` (current user), SignalR hub `/hubs/tracking` |
| BI | `/api/dashboards/{executive|operations|finance|vendors}`, `/api/reports/{report}`, `/api/reports/{report}/export?format=xlsx|pdf` (see `BI_and_Reporting_Design.md` §6.4) |
