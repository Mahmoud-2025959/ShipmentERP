# BI and Reporting Design

> Part 5 of Task 9 – management dashboards and reporting.
> Date: 1 December 2026. Status: **Planned** – this is the design the BI module will be built from. The transactional tables and indexes it reads from already exist for Sales, Operations, Vendors and Approvals.

### Coverage of the Part 5 requirements

| Requirement from the task | Section |
|---|---|
| Executive dashboard (8 metrics) | [3.1](#31-executive-dashboard) |
| Operations dashboard (5 metrics) | [3.2](#32-operations-dashboard) |
| Finance dashboard (6 metrics) | [3.3](#33-finance-dashboard) |
| Vendor dashboard (5 metrics) | [3.4](#34-vendor-dashboard) |
| Filters: date range, department, customer, vendor, shipment status, destination | [4](#4-filters) |
| Charts and tables | [3](#3-dashboards-metrics-and-formulas) (visual per metric) |
| Drill-down from metric to underlying records | [5](#5-drill-down) |
| Export to Excel or PDF | [7](#7-export) |
| Aggregated queries, not loading every transaction into the frontend | [2](#2-architecture), [6](#6-query-design-and-sample-sql) |
| How dashboard numbers stay consistent with transactional data | [8](#8-consistency-with-transactional-data) |
| Part 11: How does BI obtain data from multiple modules? | [2](#2-architecture) |
| Part 11: How does Finance calculate shipment profitability? | [6.2](#62-shipment-profitability) |

---

## 1. Principles

1. **No fake numbers.** Every number is computed from transactional tables at query time (Implementation Rule "do not create dashboards using fake hardcoded numbers").
2. **Aggregate in the database.** The API returns small result sets (KPI values, series of ≤ 24 points, top-N lists, paged rows). The frontend never receives raw transactions to sum.
3. **Reporting is separate from business rules.** BI lives in its own `Reporting` module with read-only queries over SQL views in a `bi` schema. It never calls domain methods and business handlers never call reporting queries (Implementation Rule "do not mix business rules with reporting queries").
4. **One definition per metric.** Each KPI is defined once (in a view or one query class) and reused by the dashboard, the drill-down and the export, so they always agree.
5. **Permission-protected.** `dashboard.executive` for the executive view, `reports.read` for the others; Finance numbers additionally need `finance.read`.

---

## 2. Architecture

```mermaid
flowchart LR
    subgraph Transactional schemas
      S[(sales.*)]
      O[(ops.*)]
      V[(vendor.*)]
      P[(proc.* planned)]
      F[(fin.* planned)]
      W[(wh.* planned)]
    end
    S & O & V & P & F & W --> BV[bi.* SQL views<br/>one row per shipment / invoice / month]
    BV --> Q[Reporting module<br/>MediatR queries, Dapper or EF raw SQL<br/>AsNoTracking]
    Q --> API[DashboardsController<br/>/api/dashboards/*<br/>/api/reports/*]
    API --> UI[Angular dashboards<br/>ngx-charts / Chart.js]
    API --> EXP[Export service<br/>ClosedXML → .xlsx<br/>QuestPDF → .pdf]
```

**How BI obtains data from multiple modules:** all modules share one database with one schema per module, so a view in the `bi` schema can join `sales`, `ops`, `vendor`, `proc` and `fin` directly with normal SQL. There is no ETL and no copy of the data in the prototype. The key view is `bi.ShipmentFacts` – one row per shipment with customer, destination, carrier, dates, status, revenue and cost already joined. Most dashboard queries are `GROUP BY` over this view.

If volume grows, the same views can be materialised into fact tables by a scheduled job (Hangfire) or served from a read replica, without changing the API contract (see section 9).

---

## 3. Dashboards, metrics and formulas

Definitions used below:

- **Revenue** = `CustomerInvoice.Subtotal` (excluding tax) of issued, non-cancelled invoices. Until the Finance module exists, the dashboard can show *order value* from `SalesOrders.Subtotal` labelled "Booked revenue".
- **Cost** = approved `VendorInvoice` amounts + `Expense` amounts linked to the shipment. Before the vendor invoice arrives, the approved `PurchaseOrder` amount is used as *accrued cost*.
- **Late** = `DeliveredAtUtc` (date) > `PlannedDeliveryDate`. **Delayed (open)** = `Status = Delayed`, or not delivered and `PlannedDeliveryDate < today`.

### 3.1 Executive dashboard

| Metric | Formula | Source | Visual |
|---|---|---|---|
| Total shipments | `COUNT(*)` excluding Cancelled | `ops.Shipments` | KPI card |
| Shipments in progress | status ∈ {Dispatched, InTransit, Delayed, OutForDelivery} (same as `ShipmentLifecycle.IsInProgress`) | `ops.Shipments` | KPI card |
| Delivered shipments | `Status = Delivered` | `ops.Shipments` | KPI card |
| Delayed shipments | open delayed (definition above) | `ops.Shipments` | KPI card (red) |
| Total revenue | Σ Revenue | `fin.CustomerInvoices` | KPI card + sparkline |
| Total expenses | Σ Cost | `fin.VendorInvoices`, `fin.Expenses` | KPI card |
| Estimated profit | Revenue − Cost; margin % = profit ÷ revenue | `bi.ShipmentFacts` | KPI card |
| Outstanding customer invoices | Σ (Total − AmountPaid) where status ∈ {Issued, PartiallyPaid} | `fin.CustomerInvoices` | KPI card, count + amount |

### 3.2 Operations dashboard

| Metric | Formula | Visual |
|---|---|---|
| Shipments by status | `GROUP BY Status` | donut / bar |
| Average delivery time | `AVG(DATEDIFF(hour, DispatchedAtUtc, DeliveredAtUtc)) / 24.0` for delivered | KPI card + monthly line |
| Delayed shipments by carrier | late or delayed shipments `GROUP BY` active assignment `CarrierVendorId` (internal fleet as one group) | horizontal bar |
| Shipment volume by destination | `GROUP BY DestinationCity` (count, total weight) | bar, top 10 |
| Warehouse utilisation | Σ stored volume ÷ `CapacityCbm` per warehouse | gauge per warehouse (needs Warehouse module) |

### 3.3 Finance dashboard

| Metric | Formula | Visual |
|---|---|---|
| Revenue by month | Σ Revenue `GROUP BY` invoice month | column chart, 12 months |
| Expenses by month | Σ Cost `GROUP BY` month | column chart |
| Profit and loss | revenue, cost, gross profit, margin % per month and total | table + line |
| Outstanding receivables | open AR, with ageing buckets 0–30, 31–60, 61–90, > 90 days past due | stacked bar + table |
| Outstanding vendor payables | open AP with the same buckets | stacked bar + table |
| Revenue by customer | Σ Revenue `GROUP BY CustomerId` | top-10 bar + table |

### 3.4 Vendor dashboard

| Metric | Formula | Visual |
|---|---|---|
| Shipments per vendor | count of shipments whose active assignment has `CarrierVendorId` | bar |
| Vendor delivery performance | on-time % = delivered not late ÷ delivered, per carrier | bar with target line (95 %) |
| Vendor costs | Σ approved vendor invoices / PO amounts per vendor | bar + table |
| Late deliveries | count of late deliveries per carrier, list of shipments | table |
| Vendor quality evaluation | score 0–100 = 50 % on-time + 30 % damage-free (no damage report) + 20 % invoice accuracy (invoice = PO) | scorecard table |

---

## 4. Filters

All dashboard endpoints accept the same filter object, so filters behave identically everywhere:

| Filter | Parameter | Applies to |
|---|---|---|
| Date range | `from`, `to` (inclusive dates; default = current month) | shipment `CreatedAtUtc`, or invoice date for finance metrics |
| Department | `departmentId` | approvals, expenses and employee-related metrics; others ignore it |
| Customer | `customerId` | shipments, revenue, AR |
| Vendor | `vendorId` | assignments, costs, AP, vendor metrics |
| Shipment status | `status` (repeatable) | shipment metrics |
| Destination | `destinationCity` | shipment metrics, revenue by destination |

Filters are translated into SQL `WHERE` clauses with parameters (no string concatenation). The UI keeps filters in the URL query string so a filtered dashboard can be bookmarked and shared.

---

## 5. Drill-down

Every metric has a **drill-down endpoint** that returns the underlying records with the *same filter and the same predicate* as the aggregate:

```
GET /api/dashboards/executive                         → { totalShipments: 128, delayed: 7, ... }
GET /api/reports/shipments?metric=delayed&from=...    → paged list of the 7 shipments
GET /api/shipments/{id}                               → shipment details + tracking timeline (implemented)
```

- The predicate for each metric lives in one place (e.g. `ShipmentMetricFilters.Delayed`) and is used by both the count and the list, so "7" always lists exactly 7 rows.
- Drill-down lists are server-side paged and sortable and link to the existing detail endpoints (`/api/shipments/{id}`, `/api/customers/{id}`, `/api/quotations/{id}`).
- The UI flow: click a KPI card or chart bar → list page with the filter pre-applied → click a row → record detail.

---

## 6. Query design and sample SQL

### 6.1 Core view

```sql
CREATE VIEW bi.ShipmentFacts AS
SELECT
    s.Id                     AS ShipmentId,
    s.Number                 AS ShipmentNumber,
    s.CustomerId,
    c.Name                   AS CustomerName,
    s.DestinationCity,
    s.Status,
    s.CreatedAtUtc,
    s.PlannedDeliveryDate,
    s.DispatchedAtUtc,
    s.DeliveredAtUtc,
    CASE WHEN s.DeliveredAtUtc IS NOT NULL
          AND CAST(s.DeliveredAtUtc AS date) > s.PlannedDeliveryDate THEN 1 ELSE 0 END AS IsLate,
    a.CarrierVendorId,
    so.Subtotal              AS BookedRevenue,
    ISNULL(inv.Revenue, 0)   AS InvoicedRevenue,      -- planned fin schema
    ISNULL(cost.Cost, 0)     AS Cost                  -- planned fin/proc schema
FROM ops.Shipments s
JOIN crm.Customers   c  ON c.Id  = s.CustomerId
JOIN sales.SalesOrders so ON so.Id = s.SalesOrderId
LEFT JOIN ops.ShipmentAssignments a ON a.ShipmentId = s.Id AND a.IsActive = 1
OUTER APPLY (SELECT SUM(ci.Subtotal) AS Revenue
             FROM fin.CustomerInvoices ci
             WHERE ci.ShipmentId = s.Id AND ci.Status <> 9 /* Cancelled */) inv
OUTER APPLY (SELECT SUM(x.Amount) AS Cost FROM (
                 SELECT vi.Total AS Amount FROM fin.VendorInvoices vi
                 JOIN proc.PurchaseOrders po ON po.Id = vi.PurchaseOrderId
                 WHERE po.ShipmentId = s.Id AND vi.Status IN (3, 4) /* Approved, Paid */
                 UNION ALL
                 SELECT e.Amount FROM fin.Expenses e WHERE e.ShipmentId = s.Id) x) cost;
```

The first version (before Finance/Procurement exist) omits the two `OUTER APPLY` blocks and reports `BookedRevenue` only.

### 6.2 Shipment profitability

**Profit per shipment = invoiced revenue (excl. tax) − (approved vendor invoices for that shipment's POs + shipment expenses).**

- Revenue comes from Finance's customer invoice, which was created from the sales order totals that were copied from the approved quotation – one chain, one number.
- Cost is linked to the shipment through `PurchaseOrder.ShipmentId` and `Expense.ShipmentId`.
- Tax is excluded on both sides (it is not company income).
- Before the vendor invoice arrives, the approved PO amount is used and the row is flagged `CostIsEstimated = 1`.

```sql
SELECT ShipmentNumber, CustomerName, InvoicedRevenue, Cost,
       InvoicedRevenue - Cost AS Profit,
       CASE WHEN InvoicedRevenue = 0 THEN NULL
            ELSE (InvoicedRevenue - Cost) / InvoicedRevenue END AS MarginPct
FROM bi.ShipmentFacts
WHERE CreatedAtUtc >= @from AND CreatedAtUtc < DATEADD(day, 1, @to);
```

### 6.3 Example aggregates

```sql
-- Shipments by status (operations)
SELECT Status, COUNT(*) AS Shipments
FROM ops.Shipments
WHERE CreatedAtUtc >= @from AND CreatedAtUtc < DATEADD(day, 1, @to)
GROUP BY Status;                                   -- uses IX (Status, PlannedDeliveryDate) / scan by date

-- Vendor on-time performance
SELECT a.CarrierVendorId, v.Name,
       COUNT(*)                                        AS Delivered,
       SUM(CASE WHEN f.IsLate = 0 THEN 1 ELSE 0 END)  AS OnTime,
       CAST(SUM(CASE WHEN f.IsLate = 0 THEN 1 ELSE 0 END) AS decimal(9,4)) / COUNT(*) AS OnTimePct
FROM bi.ShipmentFacts f
JOIN ops.ShipmentAssignments a ON a.ShipmentId = f.ShipmentId AND a.IsActive = 1
JOIN vendor.Vendors v ON v.Id = a.CarrierVendorId
WHERE f.Status = 8 /* Delivered */
GROUP BY a.CarrierVendorId, v.Name;

-- Revenue by month (finance)
SELECT DATEFROMPARTS(YEAR(IssueDate), MONTH(IssueDate), 1) AS Month, SUM(Subtotal) AS Revenue
FROM fin.CustomerInvoices
WHERE Status <> 9 AND IssueDate BETWEEN @from AND @to
GROUP BY DATEFROMPARTS(YEAR(IssueDate), MONTH(IssueDate), 1)
ORDER BY Month;
```

### 6.4 API contract (planned)

| Endpoint | Permission | Returns |
|---|---|---|
| `GET /api/dashboards/executive` | `dashboard.executive` | 8 KPI values |
| `GET /api/dashboards/operations` | `reports.read` | status counts, avg delivery days, delayed by carrier, top destinations, warehouse utilisation |
| `GET /api/dashboards/finance` | `reports.read` + `finance.read` | monthly series, P&L table, AR/AP ageing, revenue by customer |
| `GET /api/dashboards/vendors` | `reports.read` | per-vendor counts, on-time %, cost, late list, score |
| `GET /api/reports/{report}` | per report | paged drill-down rows |
| `GET /api/reports/{report}/export?format=xlsx|pdf` | per report | file download |

All accept the filter parameters from section 4.

---

## 7. Export

- **Excel:** ClosedXML generates `.xlsx` with one sheet per table, typed cells (numbers stay numbers), the applied filters written in the header rows, and generated-at timestamp.
- **PDF:** QuestPDF renders a one-page dashboard summary (KPI cards + tables) and multi-page report lists.
- Exports run the **same query** as the screen (same filters, same predicate), streamed from the server; large exports (> 10,000 rows) are generated by a background job and offered as a download link.
- Every export is written to the audit log (who exported which report with which filters).

---

## 8. Consistency with transactional data

| Risk | How the design prevents it |
|---|---|
| Dashboard shows a different number than the source screens | Metrics are views/queries over the live transactional tables, not copies; one predicate per metric shared by aggregate, drill-down and export |
| Revenue in Sales ≠ revenue in Finance | Sales order totals are copied once from the approved quotation and are immutable; invoices are generated from the order; DB check `Total = Subtotal + TaxAmount` |
| A document is counted twice | unique indexes: one sales order per quotation, one invoice per shipment (planned), one active assignment per shipment |
| Event not yet processed (e.g. invoice not created yet after delivery) | dashboards show the state of the source of truth; outbox lag is seconds; an "unprocessed events" indicator (`OutboxMessages` with `ProcessedOnUtc IS NULL`) is shown to admins |
| Time-zone mistakes in monthly figures | all event timestamps stored UTC; month grouping uses the company time zone (Africa/Cairo) in one function |
| Someone edits a historical document | approved/converted documents are immutable in the domain; changes are visible in the audit log |
| Verification | integration test **ERP-14** creates known shipments/invoices and asserts that each dashboard value equals a direct `COUNT`/`SUM` over the source tables |

If caching or materialised fact tables are introduced later, every KPI response will include an `asOfUtc` timestamp so users know how fresh the number is.

---

## 9. Performance

- Indexes already in place for the main filters: `Shipments (Status, PlannedDeliveryDate)`, `Shipments (CustomerId, CreatedAtUtc)`, `ShipmentAssignments (CarrierVendorId, AssignedAtUtc)`.
- Planned: `Shipments (CreatedAtUtc) INCLUDE (Status, DestinationCity)`, `CustomerInvoices (Status, DueDate)`, `CustomerInvoices (IssueDate)`.
- Dashboard endpoints run several small queries in parallel and return in one response; target < 500 ms on 100k shipments.
- Scale-up path: response cache of 60 s per filter set → read replica → nightly/hourly materialised fact tables (`bi.FactShipmentDaily`) refreshed by a Hangfire job.
