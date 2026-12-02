# Department Integration Workflows

> Part 4 of Task 9 – how departments depend on each other and share business data.
> Date: 1 December 2026.

The task says the main objective is **not** separate CRUD applications, but departments that react to each other's business events. This document shows how the 16-step end-to-end scenario runs through the modules, which events connect them, and how each integration rule is enforced. Steps are marked **Implemented** or **Planned** against the current code.

### Coverage of the Part 4 requirements

| Requirement from the task | Section |
|---|---|
| Required end-to-end business scenario (16 steps) | [2](#2-end-to-end-scenario-step-by-step) |
| Business events trigger downstream processes | [3](#3-business-event-catalogue) |
| Integration rules (7 rules) | [4](#4-integration-rules-and-how-they-are-enforced) |
| At least three sequence diagrams | [5](#5-sequence-diagrams) (five diagrams) |
| Rejection and exception paths | [5.4](#54-rejection-path-quotation-rejected-and-revised-implemented), [5.5](#55-exception-path-vendor-delivery-delayed-implemented-notifications-planned) |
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
| 5 | Operations checks warehouse availability | Operations → Warehouse | Query stock/capacity of the warehouse before allocating it | – | **Planned** (warehouse id is recorded at dispatch) |
| 6 | If external transport is needed, Procurement requests vendor quotations | Operations → Procurement | `POST /api/shipments/{id}/require-external-carrier` → status `AwaitingCarrier` → event. `OpenPurchaseRequestWhenShipmentNeedsCarrier` opens a `PurchaseRequest` (idempotent, one in progress per shipment); Procurement records quotations from approved carriers (`POST /api/purchase-requests/{id}/quotations`) | `ShipmentRequiresExternalCarrier`, `PurchaseRequestOpened` | **Implemented** |
| 7 | Procurement selects a carrier and creates a PO | Procurement | `POST /api/purchase-requests/{id}/quotations/{quotationId}/select` → draft `PurchaseOrder` with the quoted carrier and price, linked to shipment, request and quotation | `PurchaseOrderCreated` | **Implemented** |
| 8 | Management approves the PO according to policy | Procurement → Approvals | Same approval engine as step 2; seeded policies: `< 20K` → OperationsManager (OPS dept), `≥ 20K` → GeneralManager | `ApprovalRequested`, `ApprovalRequestApproved` → `PurchaseOrderApproved` (rejected → `PurchaseOrderRejected`, request re-opened) | **Implemented** |
| 9 | Operations assigns carrier and driver | Operations | `POST /api/shipments/{id}/assign`. Checks: vendor is an approved carrier, driver belongs to that carrier (or is internal when no carrier) | `ShipmentAssigned` | **Implemented**, including the check that an external carrier has an **approved PO** for the shipment (`ICarrierPurchaseVerifier`, owned by Operations, implemented by Procurement) |
| 10 | Warehouse records the dispatch | Warehouse/Operations | `POST /api/shipments/{id}/dispatch` with `warehouseId` → status `Dispatched`. Warehouse handler will write an outgoing `InventoryMovement` | `ShipmentDispatched` | Dispatch **Implemented**, inventory movement **Planned** |
| 11 | Status changes throughout transportation | Operations | `POST /api/shipments/{id}/status` (InTransit, OutForDelivery), `POST /api/shipments/{id}/delay`. Every change appends `ShipmentTracking` | `ShipmentStatusChanged`, `ShipmentDelayed` | **Implemented** |
| 12 | Customer receives shipment notifications | Notifications | Handler on `ShipmentStatusChanged` sends e-mail to the customer's primary contact via `IEmailSender` (mock adapter) and logs a `Notification` | – | **Planned** (events implemented) |
| 13 | Customer receives a delivery confirmation | Operations → Notifications | `POST /api/shipments/{id}/deliver` records receiver and POD reference, sets `WasLate` | `ShipmentDelivered` | Delivery **Implemented**, e-mail **Planned** |
| 14 | Finance generates the customer invoice | Operations → Finance | Handler on `ShipmentDelivered` creates a draft `CustomerInvoice` from the sales order totals (one invoice per shipment) | `CustomerInvoiceIssued` | **Planned** |
| 15 | Finance records vendor expenses and payments | Procurement → Finance | Vendor invoice matched to PO, approved by policy (FinanceOfficer), paid; recorded as shipment cost | `VendorInvoiceApproved`, `PaymentRecorded` | **Planned** (policy seeded) |
| 16 | Management sees revenue, cost and profit | All → BI | Aggregated SQL views over sales, finance, procurement (see `BI_and_Reporting_Design.md`) | – | **Planned** |

Closing the sales order: `SalesOrder.Complete()` (raises `SalesOrderCompleted`) exists in the domain; the Sales handler that calls it on `ShipmentDelivered` is **Planned**.

---

## 3. Business event catalogue

| Event | Raised by (owner) | Consumed by | Effect downstream | Status |
|---|---|---|---|---|
| `CustomerCreated` | Sales/CRM | (BI) | – | Raised |
| `ShipmentRequestReceived` | Sales | Notifications (planned) | acknowledge request to customer | Raised |
| `QuotationSubmittedForApproval` | Sales | – (informational) | – | Raised |
| `ApprovalRequested` | Approvals | Notifications (planned) | notify users with the required role | Raised |
| `ApprovalRequestApproved` | Approvals | **Sales** (quotation), **Procurement** (PO), Finance (vendor invoice, planned) | document moves to Approved | **Handled** for quotations and POs |
| `ApprovalRequestRejected` | Approvals | **Sales**, Procurement (planned) | document moves to Rejected, reason kept | **Handled** for quotations |
| `QuotationApproved` | Sales | **Sales** | create sales order | **Handled** |
| `QuotationRejected` | Sales | Notifications (planned) | notify sales agent | Raised |
| `SalesOrderCreated` | Sales | Operations dashboard (planned) | appears in "orders to fulfil" | Raised |
| `ShipmentCreated` | Operations | – | order → InFulfillment is done directly by `Shipment.CreateFromSalesOrder` in the same transaction | Raised |
| `ShipmentRequiresExternalCarrier` | Operations | **Procurement** | open purchase request | **Handled** |
| `PurchaseOrderApproved` | Procurement | Operations (assignment check reads it), Finance (planned) | carrier may be assigned | Raised |
| `PurchaseOrderRejected` / `PurchaseOrderCancelled` | Procurement | **Procurement** | purchase request back to `Quoted` | **Handled** |
| `ShipmentAssigned` | Operations | Notifications (planned) | notify driver/carrier | Raised |
| `ShipmentDispatched` | Operations | Warehouse (planned) | outgoing inventory movement | Raised |
| `ShipmentStatusChanged` | Operations | Notifications (planned) | customer update | Raised |
| `ShipmentDelayed` | Operations | Notifications, Vendor performance (planned) | exception on dashboards | Raised |
| `ShipmentDelivered` | Operations | Sales (complete order), Finance (invoice), Notifications – all planned | – | Raised |
| `SalesOrderCompleted` | Sales | – | – | Raised |
| `VendorRegistered` | Vendors | Notifications (planned) | ask for vendor approval | Raised |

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

Steps 1–4 and 10–11 are implemented; Procurement steps (5–9) are the planned design.

```mermaid
sequenceDiagram
    autonumber
    actor OA as Operations Agent
    participant OPS as Operations module
    participant SAL as Sales module
    participant OBX as OutboxProcessor
    participant PRC as Procurement module (planned)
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
    PRC->>CAR: request rate quotes from approved carriers
    CAR-->>PRC: VendorQuotations (price, transit days)
    PRC->>PRC: officer selects best quote → PurchaseOrder (Draft)
    PRC->>APW: StartAsync(PurchaseOrder, amount)
    APW-->>PRC: amount ≥ 20K → RequiredRole = GeneralManager
    GM->>APW: approve
    OBX->>PRC: ApprovalRequestApproved → PO Approved → raise PurchaseOrderApproved
    OBX->>OPS: PurchaseOrderApproved (carrier known)

    OA->>OPS: POST /shipments/{id}/assign {carrierVendorId, driverId, plate}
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
    participant WH as Warehouse module (planned)
    participant NTF as Notifications (planned)
    participant EML as IEmailSender (mock)
    participant SAL as Sales module
    participant FIN as Finance module (planned)
    participant BI as BI views (planned)

    WC->>OPS: POST /shipments/{id}/dispatch {warehouseId}
    OPS->>OPS: needs active assignment → Dispatched + tracking row
    OBX->>WH: ShipmentDispatched → InventoryMovement(Dispatch)
    DRV->>OPS: POST /shipments/{id}/status {InTransit, location}
    OBX->>NTF: ShipmentStatusChanged
    NTF->>EML: e-mail customer primary contact
    DRV->>OPS: POST /shipments/{id}/status {OutForDelivery}
    DRV->>OPS: POST /shipments/{id}/deliver {receivedBy, POD ref}
    OPS->>OPS: Delivered, DeliveredAtUtc, WasLate computed
    OBX->>SAL: ShipmentDelivered → SalesOrder Completed (handler planned)
    OBX->>NTF: ShipmentDelivered → delivery confirmation e-mail
    OBX->>FIN: ShipmentDelivered → CustomerInvoice (from order totals, once per shipment)
    FIN->>FIN: link vendor cost (PO / vendor invoice) to shipment
    BI->>FIN: aggregated query: revenue − cost per shipment
    BI-->>BI: executive dashboard shows profit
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

### 5.5 Exception path: vendor delivery delayed (Implemented, notifications planned)

```mermaid
sequenceDiagram
    autonumber
    actor OA as Operations Agent
    participant OPS as Operations module
    participant OBX as OutboxProcessor
    participant NTF as Notifications (planned)
    participant BI as Dashboards (planned)
    actor GM as Management

    OA->>OPS: POST /shipments/{id}/delay {reason, newPlannedDeliveryDate}
    OPS->>OPS: status → Delayed, DelayReason, tracking row
    OPS->>OPS: raise ShipmentDelayed(carrierVendorId, reason)
    OBX->>NTF: notify customer + operations manager
    BI->>OPS: query Shipments where Status = Delayed or delivered late
    GM->>BI: "Delayed shipments by carrier" → drill down to shipment SH-…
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
5. **Dashboards read the transactional data** through views, never a hand-maintained copy.

### 6.3 What happens if a downstream module or provider fails?

- The upstream change is already committed; the event stays in the outbox.
- `OutboxProcessor` records the error and **retries up to 5 times**; each message is handled in its own scope, so a failing handler leaves no half-saved data.
- Handlers are idempotent (they check the current status first), so a retry never creates a second sales order or invoice. The unique index on `SalesOrders.QuotationId` is a second safety net.
- Messages that still fail stay in the table with `Error` filled in, visible for support to fix and replay.
- External providers (e-mail, carrier API) sit behind interfaces; the planned adapters add timeouts and retry with back-off, and a failure is logged without rolling back the business transaction.
