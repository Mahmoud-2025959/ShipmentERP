# Testing Report

> Part 9 of Task 9 – test strategy, acceptance scenarios and results.
> Date: 1 December 2026.

### Coverage of the Part 9 requirements

| Requirement from the task | Section |
|---|---|
| Unit tests | [2.1](#21-unit-tests-domain-and-application--implemented), [3](#3-test-inventory) |
| Integration tests | [2.2](#22-integration-tests--project-ready-scenarios-planned), [5](#5-planned-integration-and-end-to-end-tests) |
| End-to-end workflow tests | [2.3](#23-end-to-end-workflow-tests), [5](#5-planned-integration-and-end-to-end-tests) |
| Acceptance scenarios ERP-01 … ERP-15 | [4](#4-acceptance-criteria-erp-01--erp-15) |
| Automated test results | [6](#6-automated-test-results) |

---

## 1. Test strategy

| Level | Project | Tools | What it proves |
|---|---|---|---|
| Unit – domain | `ShipmentERP.UnitTests/Domain` | xUnit, FluentAssertions | business rules and life cycles inside aggregates (no database) |
| Unit – application | `ShipmentERP.UnitTests/Application` | xUnit | permission bundles per role |
| Architecture | `ShipmentERP.ArchitectureTests` | NetArchTest | Clean Architecture dependency rules, no persistence in controllers, no public setters |
| Integration | `ShipmentERP.IntegrationTests` | `WebApplicationFactory<Program>`, SQL Server (LocalDB or Testcontainers) | HTTP → handlers → EF Core → SQL constraints → outbox → event handlers |
| End-to-end (API) | Integration project + Postman/newman | `docs/ShipmentERP.postman_collection.json` | the full department workflow through the public API with real users/roles |
| Manual / demo | Swagger UI | – | recorded demonstration |

Rules followed in the tests:

- Domain tests use a fixed clock (`DateTime` passed in) – no flaky date logic.
- Each test checks one behaviour and is named as a sentence (`Cannot_skip_lifecycle_steps`).
- Integration tests will call `OutboxProcessor.ProcessBatchAsync()` directly (it is public for this purpose) so event-driven steps are deterministic, no `Thread.Sleep`.

---

## 2. Test levels in detail

### 2.1 Unit tests (domain and application) – Implemented

27 tests across `QuotationTests`, `ShipmentTests`, `ApprovalRequestTests` and `PermissionsTests` (inventory in section 3).

### 2.2 Integration tests – project ready, scenarios planned

The project references `Microsoft.AspNetCore.Mvc.Testing`, and `Program` is exposed as `public partial class Program` for `WebApplicationFactory`. Planned setup:

- custom `ShipmentErpApiFactory` that points the connection string to a throw-away database (`ShipmentERP_Tests_<guid>` on LocalDB, or a SQL Server Testcontainer in CI), runs migrations + seed once per test run;
- helper `LoginAsAsync(role)` that returns an authenticated `HttpClient`;
- helper `DrainOutboxAsync()` that calls `ProcessBatchAsync` until no messages remain;
- each test creates its own customers/documents so tests are independent.

### 2.3 End-to-end workflow tests

- **Automated:** `EndToEndWorkflowTests` (planned, in the integration project) runs request → quotation → approval → order → shipment → delivery in one test with different users per step.
- **API collection:** the Postman collection runs the same flow (27 requests with assertions). Run with `newman run docs/ShipmentERP.postman_collection.json --insecure`.

---

## 3. Test inventory

### 3.1 Architecture tests (5)

| Test | Rule |
|---|---|
| `Domain_does_not_depend_on_other_layers_or_frameworks` | Domain has no reference to Application, Infrastructure, API, EF Core, ASP.NET |
| `Application_does_not_depend_on_infrastructure_or_api` | use cases depend only on abstractions |
| `Infrastructure_does_not_depend_on_api` | – |
| `Controllers_do_not_touch_persistence_directly` | "do not hard-code workflows in controllers" |
| `Domain_entities_have_no_public_setters` | state changes only through rule-checking methods |

### 3.2 Domain – Quotation (8)

| Test | Scenario |
|---|---|
| `Totals_are_calculated_from_lines_and_tax` | subtotal, tax, total computed from lines |
| `Creating_a_quotation_marks_the_request_as_quoted` | request status New → Quoted |
| `Cannot_submit_without_lines` | BR-01 |
| `Submitted_quotation_cannot_be_edited` | BR-02 |
| `Approved_quotation_converts_to_sales_order_with_same_values` | ERP-02 |
| `Rejected_quotation_cannot_become_a_sales_order` | ERP-12 |
| `Rejected_quotation_can_be_revised_and_resubmitted` | ERP-12 |
| `A_quotation_can_only_be_converted_once` | idempotent conversion |

### 3.3 Domain – Shipment (10)

| Test | Scenario |
|---|---|
| `Creating_a_shipment_starts_its_lifecycle_and_order_fulfilment` | ERP-03 |
| `Only_one_shipment_per_confirmed_order` | BR-08 |
| `Assigning_records_the_assignment_and_schedules_the_shipment` | ERP-04 |
| `Reassigning_releases_the_previous_assignment` | assignment history |
| `External_carrier_shipment_requires_a_carrier_vendor` | BR-11 |
| `Cannot_dispatch_before_assignment` | BR-10 |
| `Cannot_skip_lifecycle_steps` | BR-09 |
| `Full_lifecycle_keeps_a_traceable_tracking_history` | ERP-06, ERP-07 |
| `Delivered_after_planned_date_is_late` | ERP-13 data for KPIs |
| `Dispatched_shipment_cannot_be_cancelled` | BR-13 |

### 3.4 Domain – ApprovalRequest (5)

| Test | Scenario |
|---|---|
| `Policy_matches_amount_range` | policy selection by type and amount |
| `Approval_records_history_and_raises_event` | history + `ApprovalRequestApproved` |
| `Rejection_requires_a_reason` | BR-06 |
| `Requester_cannot_approve_own_request` | BR-05 |
| `A_decided_request_cannot_be_decided_again` | BR-06 |

### 3.5 Domain – Procurement (9)

| Test | Scenario |
|---|---|
| `Opening_a_request_links_it_to_the_shipment_and_raises_an_event` | step 6 trigger |
| `Adding_a_quotation_marks_the_request_as_quoted` | vendor quotations |
| `A_vendor_can_quote_only_once_per_request` | no duplicate quotes |
| `An_expired_quotation_cannot_be_selected` | validity |
| `Selecting_a_quotation_creates_a_draft_order_with_the_quoted_carrier_and_price` | step 7 |
| `Approving_an_order_raises_the_event_operations_waits_for` | step 8 |
| `A_draft_order_cannot_be_approved_without_submission` | PO life cycle |
| `A_rejected_order_lets_procurement_select_another_quotation` | ERP-12 (procurement) |
| `An_ordered_request_cannot_be_cancelled` | consistency |

### 3.6 Application – Permissions (4)

| Test | Scenario |
|---|---|
| `Every_role_has_a_permission_bundle` | no role without permissions |
| `Role_bundles_only_contain_known_permissions` | no typos in permission names |
| `Sales_agents_cannot_see_finance_or_audit_data` | ERP-11 (configuration level) |
| `Admin_has_every_permission` | – |

**Total implemented: 42 tests** (6 architecture + 36 unit).

---

## 4. Acceptance criteria ERP-01 … ERP-15

| ID | Scenario | Expected result | Covered by (implemented) | Planned automated test | Status |
|---|---|---|---|---|---|
| ERP-01 | Create a customer and shipment request | customer and request are linked | Postman "ERP-01"; FK `ShipmentRequests.CustomerId` | `CustomerAndRequestTests.Request_is_linked_to_customer` | **Covered (API collection)** |
| ERP-02 | Convert approved quotation to sales order | order created with correct values | `Approved_quotation_converts_to_sales_order_with_same_values`; Postman "ERP-02" (automatic via outbox) | `QuotationWorkflowTests.Approval_creates_sales_order_through_outbox` | **Covered** |
| ERP-03 | Create shipment from sales order | shipment life cycle starts | `Creating_a_shipment_starts_its_lifecycle_and_order_fulfilment`; Postman | `ShipmentApiTests.Create_from_order` | **Covered** |
| ERP-04 | Assign carrier and driver | assignment recorded | `Assigning_records_the_assignment_and_schedules_the_shipment`, `Reassigning_…`; Postman | `ShipmentApiTests.Assign_external_carrier_requires_approved_vendor` | **Covered** |
| ERP-05 | Dispatch shipment from warehouse | inventory movement recorded | dispatch + warehouse id recorded (`Cannot_dispatch_before_assignment`, Postman) | `WarehouseTests.Dispatch_creates_outgoing_movement` | **Partly** – inventory movement needs the Warehouse module |
| ERP-06 | Update shipment status | tracking history maintained | `Full_lifecycle_keeps_a_traceable_tracking_history`, `Cannot_skip_lifecycle_steps` | – | **Covered** |
| ERP-07 | Complete delivery | delivery confirmation recorded | `Full_lifecycle_…` (receiver, POD, `DeliveredAtUtc`), DB check `CK_Shipments_Delivered` | – | **Covered** |
| ERP-08 | Generate customer invoice | correct customer and shipment linked | – | `FinanceTests.Delivery_generates_one_invoice_for_customer_and_shipment` | **Planned** (Finance module) |
| ERP-09 | Record vendor expense | Finance records the cost | – | `FinanceTests.Vendor_invoice_is_recorded_as_shipment_cost` | **Planned** |
| ERP-10 | Calculate shipment profitability | revenue and cost reflected correctly | – | `ProfitabilityTests.Profit_equals_invoice_minus_costs` | **Planned** |
| ERP-11 | Unauthorized department accesses restricted data | access denied | `Sales_agents_cannot_see_finance_or_audit_data`; Postman "ERP-11" (403 on audit log), 403 when a sales agent approves | `AuthorizationTests.Endpoints_return_403_without_permission` (theory over all endpoints) | **Covered** |
| ERP-12 | Approval is rejected | workflow follows rejection rules | `Rejected_quotation_cannot_become_a_sales_order`, `Rejected_quotation_can_be_revised_and_resubmitted`, `Rejection_requires_a_reason` | `QuotationWorkflowTests.Rejection_moves_quotation_to_rejected` | **Covered (domain)** |
| ERP-13 | Vendor delivery is delayed | Operations and management see the exception | `POST /delay` → `Delayed` + `ShipmentDelayed` event; `GET /api/shipments?delayedOnly=true`; `Delivered_after_planned_date_is_late` | `DelayTests.Delayed_shipment_appears_in_delayed_list_and_dashboard` | **Partly** – dashboard view planned |
| ERP-14 | Generate management dashboard | aggregated data matches source records | – | `DashboardTests.Kpis_equal_direct_sql_counts_and_sums` | **Planned** (BI module) |
| ERP-15 | Add a new shipment provider adapter | existing workflows unchanged | design: `ICarrierGateway` port + adapters (`ERP_Architecture.md` §7) | `CarrierAdapterTests.Second_adapter_registered_without_changing_handlers` | **Planned** |

Summary: **8 covered, 2 partly covered, 5 planned** – the planned ones depend on the Warehouse, Finance, BI modules and the carrier adapter.

---

## 5. Planned integration and end-to-end tests

| Test class | Key tests |
|---|---|
| `AuthTests` | login returns permissions; wrong password → 401; 5 wrong attempts → lockout |
| `AuthorizationTests` | `[Theory]` over every endpoint × role from `Permissions.ByRole` → 403 when the permission is missing |
| `QuotationWorkflowTests` | submit picks policy by amount (49,999 → SalesManager, 50,000 → GeneralManager); approval → outbox → sales order; rejection; approver from wrong department → 403 |
| `ShipmentApiTests` | create, assign internal/external, pending vendor → 422, full status flow, cancel after dispatch → 422 |
| `OutboxTests` | event saved in same transaction as change; failing handler retried and error stored; duplicate delivery does not create a second sales order |
| `AuditTests` | updating a customer writes old/new values and changed columns |
| `ConstraintTests` | DB rejects second pending approval for a document, second active assignment, total ≠ subtotal + tax |
| `EndToEndWorkflowTests` | the 16-step scenario as far as implemented, with a different user per department |

---

## 6. Automated test results

The tests could not be executed while writing this report (no .NET SDK in the documentation environment). Run them locally and paste the summary here:

```bash
dotnet test ShipmentERP.slnx --logger "trx;LogFileName=test-results.trx" --collect:"XPlat Code Coverage"
```

| Project | Tests | Passed | Failed | Skipped | Duration |
|---|---|---|---|---|---|
| ShipmentERP.ArchitectureTests | 6 | _to fill_ | | | |
| ShipmentERP.UnitTests | 36 | _to fill_ | | | |
| ShipmentERP.IntegrationTests | 0 (planned) | – | – | – | – |
| **Total** | **42** | | | | |

| Run | Date | Commit | Result |
|---|---|---|---|
| Local | _to fill_ | _to fill_ | _to fill_ |
| Postman / newman (27 requests) | _to fill_ | _to fill_ | _to fill_ |

Attach `TestResults/*.trx`, the coverage report and the newman summary screenshot to the submission.
