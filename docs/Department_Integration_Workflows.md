# Department Integration Workflows

> Part 4 of Task 9 – how departments depend on each other and share business data.
> Date: 2 December 2026. All 16 steps are implemented.

The task says the main objective is **not** separate CRUD applications, but departments that react to each other's business events. This document shows how the 16-step end-to-end scenario runs through the modules, which events connect them, and how each integration rule is enforced. Every step is marked with its status against the current code (all **Implemented**).

### Coverage of the Part 4 requirements

| Requirement from the task | Section |
|---|---|
| Required end-to-end business scenario (16 steps) | [2](#2-end-to-end-scenario-step-by-step) |
| Business events trigger downstream processes | [3](#3-business-event-catalogue) |
| Integration rules (7 rules) | [4](#4-integration-rules-and-how-they-are-enforced) |
| At least three sequence diagrams | [5](#5-sequence-diagrams) (five diagrams) |
| Rejection and exception paths | [5.4](#54-rejection-path-quotation-rejected-and-revised-implemented), [5.5](#55-exception-path-vendor-delivery-delayed-implemented) |
| How a sales order becomes a shipment (Part 11 question) | [5.2](#52-sales-order--shipment--external-carrier--purchase-order) |
| How Procurement communicates with Operations (Part 11 question) | [6.1](#61-how-does-procurement-communicate-with-operations) |
| How inconsistent data between departments is prevented (Part 11 question) | [6.2](#62-how-is-inconsistent-data-between-departments-prevented) |
| What happens if a downstream module fails (Part 11 question) | [6.3](#63-what-happens-if-a-downstream-module-or-provider-fails) |

---

## 1. Integration mechanism in one paragraph

Each module changes **only its own records** inside one database transaction. When something important happens, the domain entity raises a **domain event** (for example `QuotationApproved`). An EF Core interceptor writes the event into the **outbox table in the same transaction** as the business change, so the change and the event are saved together or not at all. A background `OutboxProcessor` then delivers the event to the **handlers of other modules** (in-process, through MediatR). Each handler runs in its own scope and transaction and is **idempotent**, because delivery is at-least-once. Details are in `ERP_Architecture.md` section 5.

```mermaid
flowchart LR
    A[Command in module A] --> B[Entity changes state<br/>+ raises domain event]
    B --> C[(SaveChanges:<br/>business rows + AuditLog + OutboxMessage<br/>one transaction)]
    C --> D[OutboxProcessor<br/>polls every 2s]
    D --> E[Handler in module B<br/>idempotent]
    D --> F[Handler in module C]
    E --> G[(Module B's own tables)]
```

---

## 2. End-to-end scenario, step by step

| # | Task step | Department | How it happens in ShipmentERP | Event raised | Status |
|---|---|---|---|---|---|
| 1 | Sales receives a shipment request | Sales | `POST /api/shipment-requests` links request to an existing customer (and optional contact) | `ShipmentRequestReceived` | **Implemented** |
| 2 | Sales creates a quotation and sends it for approval | Sales → Approvals | `POST /api/quotations`, add lines, `POST /api/quotations/{id}/submit`. `ApprovalWorkflow` picks the policy by amount and opens an `ApprovalRequest` for the required role | `QuotationSubmittedForApproval`, `ApprovalRequested` | **Implemented** |
| 3 | After approval the quotation becomes a sales order | Approvals → Sales | Approver calls `POST /api/approvals/{id}/approve` → `ApprovalRequestApproved` → Sales handler approves quotation → `QuotationApproved` → handler converts it to a sales order with the same values | `ApprovalRequestApproved`, `QuotationApproved`, `SalesOrderCreated` | **Implemented** (automatic, with manual fallback endpoint) |
| 4 | Operations converts the sales order into a shipment | Operations | `POST /api/shipments` with `salesOrderId`, planned dates. Origin, destination and cargo are copied from the order; order moves to `InFulfillment` | `ShipmentCreated` | **Implemented** |
| 5 | Operations checks warehouse availability | Operations → Warehouse | `GET /api/warehouses/{id}/availability?customerId=…` returns the customer's stock per SKU and the free capacity. Dispatch refuses an unknown/inactive warehouse (`IWarehouseDirectory`, owned by Operations, implemented by Warehouse) | – | **Implemented** |
| 6 | If external transport is needed, Procurement requests vendor quotations | Operations → Procurement | `POST /api/shipments/{id}/require-external-carrier` → status `AwaitingCarrier` → event. `OpenPurchaseRequestWhenShipmentNeedsCarrier` opens a `PurchaseRequest` (idempotent, one in progress per shipment); Procurement records quotations from approved carriers (`POST /api/purchase-requests/{id}/quotations`) | `ShipmentRequiresExternalCarrier`, `PurchaseRequestOpened` | **Implemented** |
| 7 | Procurement selects a carrier and creates a PO | Procurement | `POST /api/purchase-requests/{id}/quotations/{quotationId}/select` → draft `PurchaseOrder` with the quoted carrier and price, linked to shipment, request and quotation | `PurchaseOrderCreated` | **Implemented** |
| 8 | Management approves the PO according to policy | Procurement → Approvals | Same approval engine as step 2; seeded policies: `< 20K` → OperationsManager (OPS dept), `≥ 20K` → GeneralManager | `ApprovalRequested`, `ApprovalRequestApproved` → `PurchaseOrderApproved` (rejected → `PurchaseOrderRejected`, request re-opened) | **Implemented** |
| 9 | Operations assigns carrier and driver | Operations | `POST /api/shipments/{id}/assign`. Checks: vendor is an approved carrier, driver belongs to that carrier (or is internal when no carrier) | `ShipmentAssigned` | **Implemented**, including the check that an external carrier has an **approved PO** for the shipment (`ICarrierPurchaseVerifier`, owned by Operations, implemented by Procurement) |
| 10 | Warehouse records the dispatch | Warehouse → Operations | `POST /api/warehouses/{id}/dispatches { shipmentId, lines }`: one outgoing `InventoryMovement` per line (only the shipment customer's goods, stored in that warehouse, never below zero) and the shipment moves to `Dispatched` **in the same transaction** | `GoodsDispatched`, `ShipmentDispatched` | **Implemented** |
| 11 | Status changes throughout transportation | Operations | `POST /api/shipments/{id}/status` (InTransit, OutForDelivery), `POST /api/shipments/{id}/delay`. Every change appends `ShipmentTracking` | `ShipmentStatusChanged`, `ShipmentDelayed` | **Implemented** |
| 12 | Customer receives shipment notifications | Notifications | Handlers on `ShipmentStatusChanged` (Dispatched, InTransit, OutForDelivery) and `ShipmentDelayed` queue an e-mail to the customer (one per event and recipient); `NotificationDispatchWorker` sends it through `IEmailSender` (mock or SMTP) with retries | – | **Implemented** |
| 13 | Customer receives a delivery confirmation | Operations → Notifications | `POST /api/shipments/{id}/deliver` records receiver and POD reference; handler on `ShipmentDelivered` e-mails the delivery confirmation | `ShipmentDelivered` | **Implemented** |
| 14 | Finance generates the customer invoice | Operations → Finance | `IssueCustomerInvoiceWhenShipmentDelivered` issues a `CustomerInvoice` from the sales order totals with the customer's payment terms (one active invoice per shipment, filtered unique index); the customer is e-mailed | `CustomerInvoiceIssued` | **Implemented** |
| 15 | Finance records vendor expenses and payments | Procurement → Finance | Procurement records the carrier bill against the approved PO (`POST /api/vendor-invoices`, amount ≤ PO) → approval policy "Vendor invoices" (FinanceOfficer) → `ApproveVendorInvoiceWhenApprovalApproved` → Finance pays it (`POST /api/vendor-invoices/{id}/payments`); other costs via `POST /api/expenses` | `VendorInvoiceReceived`, `VendorInvoiceApproved`, `VendorPaymentRecorded` | **Implemented** |
| 16 | Management sees revenue, cost and profit | All → BI | `GET /api/shipments/{id}/profitability` and the four dashboards (`/api/dashboards/*`) aggregate sales, finance, procurement and operations live, with drill-down and Excel/PDF export (see `BI_and_Reporting_Design.md` §0) | – | **Implemented** |

Closing the sales order: `CompleteSalesOrderWhenShipmentDelivered` (Sales) calls `SalesOrder.Complete()` when the shipment is delivered. Carrier quotations can also be collected automatically (`POST /api/purchase-requests/{id}/request-quotes`): contract carriers quote their agreed route rate, the others are asked through the carrier API adapter.

---

## 3. Business event catalogue

| Event | Raised by (owner) | Consumed by | Effect downstream | Status |
|---|---|---|---|---|
| `CustomerCreated` | Sales/CRM | (BI) | – | Raised |
| `ShipmentRequestReceived` | Sales | – | – | Raised |
| `QuotationSubmittedForApproval` | Sales | – (informational) | – | Raised |
| `ApprovalRequested` | Approvals | **Notifications** | e-mail the users holding the required role (and department) | **Handled** |
| `ApprovalRequestApproved` | Approvals | **Sales** (quotation), **Procurement** (PO), **Finance** (vendor invoice) | document moves to Approved | **Handled** |
| `ApprovalRequestRejected` | Approvals | **Sales**, **Procurement**, **Finance** | document moves to Rejected, reason kept | **Handled** |
| `QuotationApproved` | Sales | **Sales** | create sales order | **Handled** |
| `QuotationRejected` | Sales | – | – | Raised |
| `SalesOrderCreated` | Sales | (dashboards read the table) | – | Raised |
| `ShipmentCreated` | Operations | – | order → InFulfillment is done directly by `Shipment.CreateFromSalesOrder` in the same transaction | Raised |
| `ShipmentRequiresExternalCarrier` | Operations | **Procurement** | open purchase request | **Handled** |
| `PurchaseOrderApproved` | Procurement | Operations (assignment check reads it), Finance/BI (accrued cost) | carrier may be assigned; cost shown as accrued until invoiced | Raised |
| `PurchaseOrderRejected` / `PurchaseOrderCancelled` | Procurement | **Procurement** | purchase request back to `Quoted` | **Handled** |
| `ShipmentAssigned` | Operations | – | – | Raised |
| `ShipmentDispatched` | Operations | (movements are written in the same transaction by the warehouse dispatch) | – | Raised |
| `ShipmentStatusChanged` | Operations | **Notifications** | customer e-mail (Dispatched, InTransit, OutForDelivery) | **Handled** |
| `ShipmentDelayed` | Operations | **Notifications**; dashboards (delayed KPI, delays by carrier) | customer e-mail; exception visible to Operations and Management | **Handled** |
| `ShipmentDelivered` | Operations | **Sales** (complete order), **Finance** (issue invoice), **Notifications** (delivery confirmation) | – | **Handled** |
| `SalesOrderCompleted` | Sales | – | – | Raised |
| `VendorRegistered` | Vendors | – | – | Raised |
| `CustomerInvoiceIssued` | Finance | **Notifications** | invoice e-mail to the customer | **Handled** |
| `VendorInvoiceReceived` / `VendorInvoiceApproved` | Finance | Approvals / BI | approval request; confirmed cost | **Handled** |
| `GoodsReceived` / `GoodsDispatched` / `GoodsLossReported` | Warehouse | audit log, dashboards | stock history, damage reporting | Raised |

Rule for adding a new downstream process: **add a handler, do not change the module that raises the event.** This is how ERP-15 ("add a new shipment provider adapter, existing workflows unchanged") is satisfied.

---

## 4. Integration rules and how they are enforced

| Integration rule (from the task) | How ShipmentERP enforces it |
|---|---|
| A department must not duplicate another department's master data | One table per master entity (`crm.Customers`, `vendor.Vendors`, `org.Employees`); other modules store only the foreign key. Internal drivers reference `Employee` instead of copying name/phone (check constraint `CK_Drivers_Owner`). |
| Shipment, customer, vendor, employee and financial records have consistent relationships | Foreign keys with `Restrict` delete; `Shipment` → `SalesOrder` → `Quotation` → `ShipmentRequest` → `Customer` chain; unique indexes (`SalesOrders.QuotationId`, one active `ShipmentAssignment`). Values copied between documents (e.g. order totals) are copied once at conversion and then immutable. |
| Important business actions are recorded in an audit log | `AuditAndOutboxInterceptor` writes an `AuditLog` row (old values, new values, changed columns, user, trace id) for **every** insert/update/delete in the same transaction. Nobody has to remember to call it. |
| Approval workflows are configurable by role or department | `ApprovalPolicy` rows: document type + amount range → required role + optional department. Changing the rule is a data change, not a deployment. |
| Business events trigger downstream processes | Domain events → transactional outbox → idempotent handlers (section 1). |
| Every shipment has a traceable life cycle | State machine `ShipmentLifecycle` rejects illegal jumps; every transition appends a `ShipmentTracking` row; assignments are kept as history (released, not deleted). |
| Changes in one department are reflected in dashboards and reports | Dashboards read from SQL views over the transactional tables (no copied numbers, no hard-coded values). See `BI_and_Reporting_Design.md` section 6. |

---

## 5. Sequence diagrams

### 5.1 Quotation → approval → sales order (Implemented)

```mermaid
sequenceDiagram
    autonumber
    actor SA as Sales Agent
    participant API as API (QuotationsController)
    participant SAL as Sales module
    participant APW as Approval workflow
    participant DB as SQL Server (one transaction)
    participant OBX as OutboxProcessor
    actor SM as Sales Manager

    SA->>API: POST /api/shipment-requests
    API->>SAL: CreateShipmentRequestCommand
    SAL->>DB: insert ShipmentRequest + AuditLog + Outbox(ShipmentRequestReceived)
    SA->>API: POST /api/quotations, POST /lines
    SA->>API: POST /api/quotations/{id}/submit
    API->>SAL: SubmitQuotationCommand
    SAL->>SAL: Quotation.SubmitForApproval() (≥1 line, not expired)
    SAL->>APW: StartAsync(Quotation, total)
    APW->>DB: find policy (type + amount range)
    APW-->>SAL: ApprovalRequest(RequiredRole = SalesManager, dept = SALES)
    SAL->>DB: save Quotation(PendingApproval) + ApprovalRequest + Outbox
    API-->>SA: 200 {status: PendingApproval, requiredRole}

    SM->>API: GET /api/approvals/pending
    SM->>API: POST /api/approvals/{id}/approve
    API->>APW: ApproveRequestCommand (checks role, department, not own request)
    APW->>DB: ApprovalRequest(Approved) + ApprovalHistory + Outbox(ApprovalRequestApproved)

    OBX->>DB: poll unprocessed messages
    OBX->>SAL: ApprovalRequestApproved
    SAL->>DB: Quotation(Approved) + Outbox(QuotationApproved)
    OBX->>SAL: QuotationApproved
    SAL->>SAL: ConvertQuotationToSalesOrderCommand
    SAL->>DB: SalesOrder(Confirmed, same totals) + Quotation(ConvertedToOrder) + Outbox(SalesOrderCreated)
```

### 5.2 Sales order → shipment → external carrier → purchase order

All steps in this diagram are implemented.

```mermaid
sequenceDiagram
    autonumber
    actor OA as Operations Agent
    participant OPS as Operations module
    participant SAL as Sales module
    participant OBX as OutboxProcessor
    participant PRC as Procurement module
    participant CON as Vendor contracts
    participant CAR as ICarrierGateway (mock)
    participant APW as Approval workflow
    actor GM as General Manager

    OA->>OPS: POST /api/shipments {salesOrderId, planned dates}
    OPS->>SAL: load SalesOrder (must be Confirmed)
    OPS->>OPS: Shipment.CreateFromSalesOrder() copies origin, destination, cargo
    OPS->>SAL: SalesOrder → InFulfillment
    OPS-->>OA: 201 shipment SH-2026-000001 (Created)

    OA->>OPS: POST /shipments/{id}/require-external-carrier {reason}
    OPS->>OPS: status → AwaitingCarrier, raise ShipmentRequiresExternalCarrier
    OBX->>PRC: ShipmentRequiresExternalCarrier
    PRC->>PRC: create PurchaseRequest linked to shipment
    PRC->>CON: agreed rates of carriers with an effective contract for the route
    CON-->>PRC: contract quotations (rate × weight, minimum charge)
    PRC->>CAR: request rate quotes from the remaining approved carriers
    CAR-->>PRC: market quotations (price, transit days)
    PRC->>PRC: officer selects best quote → PurchaseOrder (Draft)
    PRC->>APW: StartAsync(PurchaseOrder, amount)
    APW-->>PRC: amount ≥ 20K → RequiredRole = GeneralManager
    GM->>APW: approve
    OBX->>PRC: ApprovalRequestApproved → PO Approved → raise PurchaseOrderApproved
    OBX->>OPS: PurchaseOrderApproved (carrier known)

    OA->>OPS: POST /shipments/{id}/assign {carrierVendorId, driverId, plate}
    OPS->>PRC: ICarrierPurchaseVerifier: approved PO for this carrier?
    OPS->>OPS: check approved carrier + driver belongs to carrier
    OPS->>OPS: ShipmentAssignment(active), status → Scheduled
```

### 5.3 Dispatch → tracking → delivery → invoice → dashboard

```mermaid
sequenceDiagram
    autonumber
    actor WC as Warehouse Clerk
    actor DRV as Driver / Ops Agent
    participant OPS as Operations module
    participant OBX as OutboxProcessor
    participant WH as Warehouse module
    participant NTF as Notifications
    participant EML as IEmailSender (mock)
    participant SAL as Sales module
    participant FIN as Finance module
    participant BI as BI dashboards

    WC->>WH: POST /warehouses/{id}/dispatches {shipmentId, lines}
    WH->>WH: InventoryMovement(Dispatch) per line, stock never below zero
    WH->>OPS: same transaction: Shipment → Dispatched (needs active assignment) + tracking row
    OBX->>NTF: ShipmentStatusChanged(Dispatched)
    NTF->>EML: e-mail customer
    DRV->>OPS: POST /shipments/{id}/status {InTransit, location}
    OBX->>NTF: ShipmentStatusChanged
    NTF->>EML: e-mail customer primary contact
    DRV->>OPS: POST /shipments/{id}/status {OutForDelivery}
    DRV->>OPS: POST /shipments/{id}/deliver {receivedBy, POD ref}
    OPS->>OPS: Delivered, DeliveredAtUtc, WasLate computed
    OBX->>SAL: ShipmentDelivered → SalesOrder Completed
    OBX->>NTF: ShipmentDelivered → delivery confirmation e-mail
    OBX->>FIN: ShipmentDelivered → CustomerInvoice (from order totals, once per shipment)
    OBX->>NTF: CustomerInvoiceIssued → invoice e-mail
    FIN->>FIN: vendor invoice (approved by FinanceOfficer) confirms the carrier cost
    BI->>FIN: aggregate SQL: revenue − (carrier cost + accrued + expenses)
    BI-->>BI: executive dashboard shows profit, drill-down to the shipment
```

### 5.4 Rejection path: quotation rejected and revised (Implemented)

```mermaid
sequenceDiagram
    autonumber
    actor SA as Sales Agent
    actor GM as General Manager
    participant APW as Approval workflow
    participant OBX as OutboxProcessor
    participant SAL as Sales module

    SA->>SAL: submit quotation, total = 80,000 EGP
    SAL->>APW: StartAsync → policy "50K and above" → GeneralManager
    GM->>APW: POST /approvals/{id}/reject {comment: "margin too low"}
    APW->>APW: reason required, status Rejected, history row
    OBX->>SAL: ApprovalRequestRejected
    SAL->>SAL: Quotation → Rejected (RejectionReason saved)
    Note over SAL: ConvertToSalesOrder is refused for a rejected quotation (ERP-12)
    SA->>SAL: POST /quotations/{id}/revise → Draft
    SA->>SAL: change lines, submit again → new ApprovalRequest
```

### 5.5 Exception path: vendor delivery delayed (Implemented)

```mermaid
sequenceDiagram
    autonumber
    actor OA as Operations Agent
    participant OPS as Operations module
    participant OBX as OutboxProcessor
    participant NTF as Notifications
    participant BI as Dashboards
    actor GM as Management

    OA->>OPS: POST /shipments/{id}/delay {reason, newPlannedDeliveryDate}
    OPS->>OPS: status → Delayed, DelayReason, tracking row
    OPS->>OPS: raise ShipmentDelayed(carrierVendorId, reason)
    OBX->>NTF: ShipmentDelayed → e-mail the customer
    BI->>OPS: ShipmentMetrics.DelayedOn(today): Delayed, or open after planned delivery
    GM->>BI: operations dashboard "Delayed by carrier" → GET /dashboards/shipments?metric=Delayed&vendorId=… → SH-…
    OA->>OPS: POST /status {InTransit} (Delayed → InTransit allowed)
```

---

## 6. Answers to the related Part 11 questions

### 6.1 How does Procurement communicate with Operations?

Only through **events and IDs**, never by writing each other's tables. Operations raises `ShipmentRequiresExternalCarrier` (implemented); Procurement reacts by opening a purchase request. When the PO is approved, Procurement raises `PurchaseOrderApproved` and Operations can assign the selected carrier. Either side can be changed or tested without the other.

### 6.2 How is inconsistent data between departments prevented?

1. **Single owner per record** – one customer table, one vendor table.
2. **Copy-once at document conversion** – a sales order copies quotation totals at conversion; they cannot be changed afterwards, so Sales and Finance always see the same amount.
3. **Database constraints** – unique indexes, check constraints, foreign keys.
4. **One transaction for change + event** (outbox) – an event is never published for a change that was rolled back, and a change is never saved without its event.
5. **Dashboards read the transactional data** with aggregate queries through one shared filter scope, never a hand-maintained copy; KPI definitions live in the domain (`ShipmentMetrics`, invoice status sets, `ShipmentProfitability`).
6. **Stock is changed only through movements**, with a row version on each stock line: two concurrent dispatches of the same goods cannot both succeed (`409`).

### 6.3 What happens if a downstream module or provider fails?

- The upstream change is already committed; the event stays in the outbox.
- `OutboxProcessor` records the error and **retries up to 5 times**; each message is handled in its own scope, so a failing handler leaves no half-saved data.
- Handlers are idempotent (they check the current status first), so a retry never creates a second sales order or invoice. The unique index on `SalesOrders.QuotationId` is a second safety net.
- Messages that still fail stay in the table with `Error` filled in, visible for support to fix and replay.
- External providers sit behind interfaces. E-mails are first stored as `Notification` rows and sent by a background worker with up to 5 attempts, so an e-mail outage never rolls back a business transaction; failed messages keep `LastError`. A carrier API failure only affects `request-quotes`; quotations can still be entered manually.
