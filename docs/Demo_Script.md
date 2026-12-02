# Demo Script and Screenshot Checklist

> How to present the ShipmentERP prototype in about 15 minutes, and which screenshots to capture for the submission.
> Date: 2 December 2026.

---

## 1. Before the demo

| # | Check |
|---|---|
| 1 | Start a fresh stack: `docker compose down -v && docker compose up --build`, or locally: drop the database, `dotnet run --project src/ShipmentERP.API --launch-profile https`, then `cd frontend && npm start` |
| 2 | Open the frontend (`http://localhost:8081` in Docker, `http://localhost:4200` locally) and Swagger (`/swagger`) in a second tab |
| 3 | Use a private window per role, or sign out between steps – the login page has a drop-down with all demo users (password `Passw0rd!`) |
| 4 | Keep the green CI run and `dotnet test` output ready to show at the end |

Demo users:

| Role | E-mail |
|---|---|
| General manager | `karim.fathy@nileexpress.test` |
| Sales manager | `mona.adel@nileexpress.test` |
| Sales agent | `omar.saeed@nileexpress.test` |
| Operations manager | `hany.mostafa@nileexpress.test` |
| Operations agent | `sara.nabil@nileexpress.test` |
| Warehouse clerk | `youssef.ali@nileexpress.test` |
| Procurement officer | `dina.samir@nileexpress.test` |
| Finance officer | `ahmed.gamal@nileexpress.test` |
| HR officer | `nour.hassan@nileexpress.test` |
| Administrator | `tarek.ibrahim@nileexpress.test` |

---

## 2. Storyline (the 16-step workflow)

The message to repeat during the demo: **one record flows through every department; nobody re-types another department's
data, and every hand-over is an event, an approval or a link.**

| Step | Who | Where in the UI | What to point out |
|---|---|---|---|
| 0 | Sales agent | sidebar | the menu shows only Sales screens – permissions come from the JWT; the API enforces them again |
| 1–2 | Sales agent | Quotations → **New shipment request and quotation** → **Create quotation** → **Submit for approval** | customer picked from master data (not typed); the amount decides which approval policy applies |
| 3 | Sales manager / General manager | Approvals → **Waiting for me** → **Approve** | approver comes from the configurable policy; after approval the sales order appears by itself (outbox event) |
| 4 | Operations agent | Sales orders → click the confirmed order | the shipment is created from the order – same customer, cargo and route, linked by id |
| 5–6 | Operations agent | Shipment → **Needs external carrier** | Procurement receives a purchase request automatically |
| 7 | Procurement officer | Purchase requests → **Request carrier quotes** → select the best quotation | quotes come from vendor contract rates and the carrier adapter (mock API) |
| 8 | General manager / Operations manager | Approvals → **Approve** the purchase order | approval policy by amount and department |
| 9 | Operations agent | Shipment → **Assign** | only the carrier with an approved PO and its drivers can be assigned |
| 10 | Warehouse clerk / Operations agent | Warehouses → **Receive**, then Shipment → **Dispatch** | an outgoing inventory movement linked to the shipment; stock can never go negative |
| 11 | Operations agent | Shipment → **Mark …** / **Report delay** | buttons come from the allowed next statuses computed by the domain; tracking history grows |
| 12–13 | Operations agent | Shipment → **Confirm delivery** | receiver + proof of delivery; the customer e-mails are visible in the API log (mock e-mail adapter) |
| 14 | Finance officer | Customer invoices | the invoice was issued automatically on delivery, with the sales order amounts and the same customer |
| 15 | Procurement / Finance | Vendor invoices → record, approve, pay | carrier bill linked to the PO, the shipment and the vendor |
| 16 | General manager | Executive dashboard | revenue, costs and profit changed; click a KPI → drill-down list of the shipments behind it; export to Excel / PDF |

Finish with:

- Shipment detail → **Profitability** (revenue − carrier cost − expenses, the same rule the dashboards use).
- Audit log (Administrator) – every important action with user, time and old/new values.
- Sign in as the HR officer and open `/shipments` directly in the address bar → blocked; in Swagger the same call returns **403** (ERP-11).
- Approval policies (Administrator) – change a threshold to show that workflows are configuration, not code.

---

## 3. Technical close (2–3 minutes)

1. `ERP_Architecture.md` diagram: modular monolith, Clean Architecture, outbox, adapters.
2. Swap of the carrier adapter: `CarrierAdapterTests` registers a second provider and the workflow is unchanged (ERP-15).
3. `dotnet test` / the CI run: unit, architecture and integration tests, including the end-to-end workflow and dashboard consistency (ERP-14).

---

## 4. Screenshot checklist

Save the files in `docs/screenshots/` with these names; `Testing_Report.md` and the presentation refer to them.

| # | File | Screen | Shows |
|---|---|---|---|
| 01 | `01-login.png` | Login | demo users drop-down |
| 02 | `02-sidebar-sales-agent.png` | Shell as Sales agent | menu filtered by permission |
| 03 | `03-new-quotation.png` | New shipment request and quotation | customer from master data, lines, totals |
| 04 | `04-approvals-waiting.png` | Approvals → Waiting for me | pending quotation with policy and approver role |
| 05 | `05-sales-order.png` | Sales orders | order created by the outbox after approval |
| 06 | `06-shipment-detail.png` | Shipment detail | status, allowed next steps, assignment, tracking history |
| 07 | `07-purchase-request-quotes.png` | Purchase requests | vendor quotations (contract rate vs. carrier API) |
| 08 | `08-purchase-order-approval.png` | Approvals | purchase order waiting for management |
| 09 | `09-warehouse-stock.png` | Warehouses | stock, movements linked to the shipment |
| 10 | `10-delivery-confirmed.png` | Shipment detail | Delivered, receiver, full tracking history |
| 11 | `11-customer-invoice.png` | Customer invoices | invoice issued on delivery |
| 12 | `12-vendor-invoice-paid.png` | Vendor invoices | carrier bill approved and paid |
| 13 | `13-profitability.png` | Shipment detail → Profitability | revenue, costs, profit, margin |
| 14 | `14-executive-dashboard.png` | Executive dashboard | KPIs and charts over live data |
| 15 | `15-drill-down.png` | Drill-down | the records behind a KPI |
| 16 | `16-operations-dashboard.png` | Operations dashboard | by status, delayed by carrier, by destination, warehouse use |
| 17 | `17-finance-dashboard.png` | Finance dashboard | revenue/expenses by month, receivables, payables |
| 18 | `18-vendor-dashboard.png` | Vendor dashboard | volume, on-time rate, costs, quality |
| 19 | `19-export-excel.png` | Exported Excel file | same figures as the dashboard |
| 20 | `20-audit-log.png` | Audit log | actions with old/new values |
| 21 | `21-approval-policies.png` | Approval policies | thresholds per document type and role |
| 22 | `22-hr-employees.png` | Employees / Attendance | HR records and attendance overview |
| 23 | `23-forbidden-403.png` | Swagger | 403 for a department without permission |
| 24 | `24-swagger.png` | Swagger UI | API surface |
| 25 | `25-tests-green.png` | Test output / GitHub Actions | all test jobs passing |
| 26 | `26-docker-compose.png` | Terminal | the three containers running |

---

## 5. If something goes wrong during the demo

| Symptom | Quick fix |
|---|---|
| Sales order does not appear after approval | the outbox runs every 2 s – refresh; check `outbox.OutboxMessages.Error` |
| A button is missing | the signed-in role lacks the permission – switch user (see the table above) |
| Assignment rejected | the purchase order is not approved yet, or the driver belongs to another carrier |
| Dispatch rejected | receive the goods into the warehouse first; stock cannot go below zero |
| Dashboards empty | the filter date range excludes today's data – clear the filters |
