# Testing Report

> Part 9 of Task 9 – test strategy, acceptance scenarios and results.
> Date: 2 December 2026.

### Coverage of the Part 9 requirements

| Requirement from the task | Section |
|---|---|
| Unit tests | [2.1](#21-unit-tests-domain-and-application--implemented), [3](#3-test-inventory) |
| Integration tests | [2.2](#22-integration-tests--implemented), [5](#5-integration-and-end-to-end-tests-implemented) |
| End-to-end workflow tests | [2.3](#23-end-to-end-workflow-tests--implemented), [5](#5-integration-and-end-to-end-tests-implemented) |
| Acceptance scenarios ERP-01 … ERP-15 | [4](#4-acceptance-criteria-erp-01--erp-15) |
| Automated test results | [6](#6-automated-test-results) |

---

## 1. Test strategy

| Level | Project | Tools | What it proves |
|---|---|---|---|
| Unit – domain | `ShipmentERP.UnitTests/Domain` | xUnit, FluentAssertions | business rules and life cycles inside aggregates (no database) |
| Unit – application | `ShipmentERP.UnitTests/Application` | xUnit | permission bundles per role, report table generation |
| Architecture | `ShipmentERP.ArchitectureTests` | NetArchTest | Clean Architecture dependency rules, no persistence in controllers, no public setters |
| Integration | `ShipmentERP.IntegrationTests` | `WebApplicationFactory<Program>`, SQL Server (LocalDB locally, service container in CI) | HTTP → handlers → EF Core → SQL constraints → outbox → event handlers |
| End-to-end (API) | Integration project + Postman/newman | `docs/ShipmentERP.postman_collection.json` | the full department workflow through the public API with real users/roles |
| Manual / demo | Swagger UI | – | recorded demonstration |

Rules followed in the tests:

- Domain tests use a fixed clock (`DateTime` passed in) – no flaky date logic.
- Each test checks one behaviour and is named as a sentence (`Cannot_skip_lifecycle_steps`).
- Integration tests let the real outbox processor run and wait for its effect with `Eventually.Assert` (polling with a timeout) – no fixed `Thread.Sleep`.

---

## 2. Test levels in detail

### 2.1 Unit tests (domain and application) – Implemented

27 tests across `QuotationTests`, `ShipmentTests`, `ApprovalRequestTests` and `PermissionsTests` (inventory in section 3).

### 2.2 Integration tests – Implemented

`tests/ShipmentERP.IntegrationTests` runs the real API in memory and talks to it over HTTP:

- `ShipmentErpFactory` (`WebApplicationFactory<Program>`, Development environment) drops and recreates a throw-away database
  once per run (`SHIPMENTERP_TEST_CONNECTION`, default LocalDB `ShipmentERP_IntegrationTests`), so migrations, role/permission
  sync and the demo seed run exactly as on a fresh install. All test classes share it through the `ApiCollection` xUnit collection.
- `ApiClient.LoginAsync(factory, DemoUsers.X)` logs in as a seeded demo user and returns an authenticated client – every step
  uses the user of the department that owns it, so permissions are tested on the way.
- The real outbox processor runs in the background; event-driven steps (approval → sales order, delivery → invoice) are awaited
  with `Eventually.Assert(...)`, which polls until the condition holds (30 s timeout) instead of sleeping a fixed time.
- `ApiPaths` / `ApiActions` / `QueryParameters` hold every URL piece – no string literals inside the tests.
- Each test creates its own customer and documents, so tests do not depend on each other's data.

### 2.3 End-to-end workflow tests – Implemented

- **Automated:** `EndToEndWorkflowTests` drives the full 16-step scenario through `WorkflowDriver` (request → quotation →
  approval → sales order → shipment → vendor quotations → purchase order → management approval → assignment → dispatch →
  status updates → delivery → customer invoice → vendor invoice and payment → profitability) with a different user per department,
  and asserts ERP-01 … ERP-10 along the way.
- **API collection:** the Postman collection runs the same flow with assertions:
  `newman run docs/ShipmentERP.postman_collection.json --insecure`.
- **UI:** the same flow can be clicked through in the Angular frontend; see `Demo_Script.md`.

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

### 3.7 Domain – Finance (10)

| Test | Scenario |
|---|---|
| `Invoice_for_a_delivered_shipment_copies_the_sales_order_amounts_and_customer` | ERP-08 |
| `A_shipment_that_is_not_delivered_cannot_be_invoiced` | BR-17 |
| `Partial_then_full_payment_moves_the_invoice_to_paid` | AR life cycle |
| `A_payment_cannot_exceed_the_outstanding_amount` | consistency |
| `An_unpaid_invoice_is_overdue_after_its_due_date` | AR aging |
| `Vendor_invoice_is_linked_to_the_purchase_order_shipment_and_vendor` | ERP-09 |
| `Vendor_invoice_cannot_exceed_the_purchase_order` | BR-19 |
| `Vendor_invoice_must_be_approved_before_it_is_paid` | segregation of duties |
| `Profitability_is_revenue_minus_carrier_cost_and_expenses` | ERP-10 |
| `Profitability_without_invoices_is_flagged_as_an_estimate` | ERP-10 |

### 3.8 Domain – Notifications (3)

| Test | Scenario |
|---|---|
| `A_new_email_is_pending_with_a_normalised_recipient` | queue |
| `A_sent_notification_is_not_retried` | idempotency |
| `Failures_are_retried_until_the_maximum_number_of_attempts` | provider failure (Part 11) |

### 3.9 Domain – Warehouse (8)

| Test | Scenario |
|---|---|
| `Receiving_goods_increases_stock_and_records_a_movement` | incoming goods |
| `Dispatching_for_a_shipment_records_an_outgoing_movement_linked_to_the_shipment` | **ERP-05** |
| `Stock_can_never_go_negative` | BR-21 |
| `Another_customers_goods_cannot_be_dispatched_for_a_shipment` | BR-21 |
| `Goods_must_be_dispatched_from_the_shipment_origin_warehouse` | BR-21 |
| `Damaged_goods_are_written_off_with_a_reason` | damage reporting |
| `A_receipt_is_not_a_loss` | movement types |
| `A_warehouse_refuses_goods_beyond_its_capacity` | BR-22, utilisation |

### 3.10 Domain – Reporting rules (6)

| Test | Scenario |
|---|---|
| `A_shipment_still_open_after_its_planned_delivery_date_counts_as_delayed` | ERP-13 KPI definition |
| `A_delivery_after_the_planned_date_is_late` | on-time KPI |
| `A_vendor_evaluation_scores_three_criteria_and_averages_them` | vendor quality |
| `A_score_outside_one_to_five_is_rejected` | validation |
| `Only_an_approved_order_of_the_same_vendor_can_be_evaluated` | evaluation rules |
| `Company_profit_uses_the_same_rule_as_shipment_profitability` | ERP-14 consistency |

### 3.11 Domain – HR and agreements (8)

| Test | Scenario |
|---|---|
| `A_check_in_after_the_grace_period_is_late_and_hours_are_counted_at_check_out` | attendance |
| `An_employee_on_leave_cannot_check_in_and_returns_to_active` | BR-24, leave |
| `A_terminated_employee_cannot_change_status_again` | employee life cycle |
| `A_check_out_without_check_in_is_rejected` | attendance |
| `A_contract_rate_prices_by_weight_with_a_minimum_charge` | vendor rates |
| `A_route_can_only_be_priced_once_per_contract_and_a_terminated_contract_is_not_effective` | BR-25 |
| `A_customer_discount_above_the_maximum_is_rejected` | customer contracts |
| `Approval_policies_for_the_same_document_type_must_not_overlap` | BR-23 |

### 3.12 Application – Report tables (7)

| Test | Scenario |
|---|---|
| `Headers_are_derived_from_property_names` (4 cases) | export headers without hand-written labels |
| `A_kpi_record_becomes_a_metric_value_table_without_identifiers` | export layout |
| `A_list_becomes_one_row_per_item_and_skips_guid_columns` | export layout |
| `Report_values_are_formatted_with_the_invariant_culture` | PDF values |

**Total implemented: 86 tests** (6 architecture + 80 unit).

---

## 4. Acceptance criteria ERP-01 … ERP-15

| ID | Scenario | Expected result | Covered by (implemented) | Integration test | Status |
|---|---|---|---|---|---|
| ERP-01 | Create a customer and shipment request | customer and request are linked | Postman "ERP-01"; FK `ShipmentRequests.CustomerId` | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-02 | Convert approved quotation to sales order | order created with correct values | `Approved_quotation_converts_to_sales_order_with_same_values`; Postman "ERP-02" (automatic via outbox) | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-03 | Create shipment from sales order | shipment life cycle starts | `Creating_a_shipment_starts_its_lifecycle_and_order_fulfilment`; Postman | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-04 | Assign carrier and driver | assignment recorded | `Assigning_records_the_assignment_and_schedules_the_shipment`, `Reassigning_…`; Postman | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-05 | Dispatch shipment from warehouse | inventory movement recorded | `Dispatching_for_a_shipment_records_an_outgoing_movement_linked_to_the_shipment`, `Stock_can_never_go_negative`; `POST /api/warehouses/{id}/dispatches` | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-06 | Update shipment status | tracking history maintained | `Full_lifecycle_keeps_a_traceable_tracking_history`, `Cannot_skip_lifecycle_steps` | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-07 | Complete delivery | delivery confirmation recorded | `Full_lifecycle_…` (receiver, POD, `DeliveredAtUtc`), DB check `CK_Shipments_Delivered` | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-08 | Generate customer invoice | correct customer and shipment linked | `Invoice_for_a_delivered_shipment_copies_the_sales_order_amounts_and_customer`; automatic on delivery (`GET /api/customer-invoices?shipmentId=`) | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-09 | Record vendor expense | Finance records the cost | `Vendor_invoice_is_linked_to_the_purchase_order_shipment_and_vendor`, `Vendor_invoice_must_be_approved_before_it_is_paid`; `POST /api/vendor-invoices`, `POST /api/expenses` | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-10 | Calculate shipment profitability | revenue and cost reflected correctly | `Profitability_is_revenue_minus_carrier_cost_and_expenses`, `…_flagged_as_an_estimate`; `GET /api/shipments/{id}/profitability` | `EndToEndWorkflowTests` | **Covered (automated)** |
| ERP-11 | Unauthorized department accesses restricted data | access denied | `Sales_agents_cannot_see_finance_or_audit_data`; Postman "ERP-11" (403 on audit log), 403 when a sales agent approves | `AuthorizationTests.A_department_cannot_read_another_departments_restricted_data` | **Covered (automated)** |
| ERP-12 | Approval is rejected | workflow follows rejection rules | `Rejected_quotation_cannot_become_a_sales_order`, `Rejected_quotation_can_be_revised_and_resubmitted`, `Rejection_requires_a_reason` | – (candidate, see §5) | **Covered (domain + API)** |
| ERP-13 | Vendor delivery is delayed | Operations and management see the exception | `POST /delay` → `Delayed`, customer e-mail; `A_shipment_still_open_after_its_planned_delivery_date_counts_as_delayed`; executive "delayed" KPI, operations "delayed by carrier", drill-down `?metric=Delayed` | – | **Covered** |
| ERP-14 | Generate management dashboard | aggregated data matches source records | four dashboards over live data through one filter scope; drill-down list adds up to the figure; export runs the same query; `Company_profit_uses_the_same_rule_as_shipment_profitability` | `DashboardConsistencyTests` (KPIs vs direct queries; drill-down count = KPI) | **Covered (automated)** |
| ERP-15 | Add a new shipment provider adapter | existing workflows unchanged | `ICarrierGateway` port with `MockCarrierGateway`; contract rates via `ICarrierContractRates`; replacing the adapter is one DI line (`API_Documentation.md` §7) | `CarrierAdapterTests.A_new_carrier_provider_is_used_without_changing_the_procurement_workflow` | **Covered (automated)** |

Summary: **all 15 scenarios covered**; ERP-01 … ERP-11, ERP-14 and ERP-15 are also automated end-to-end in the integration tests (section 5). ERP-12 and ERP-13 are covered by unit tests and the API collection.

---

## 5. Integration and end-to-end tests (implemented)

| Test class | Tests | What it proves |
|---|---|---|
| `EndToEndWorkflowTests` | `A_customer_request_flows_through_every_department_to_a_profitable_paid_shipment` | ERP-01 … ERP-10 in one run: every document links to the previous one, the outbox creates the sales order and the invoice, tracking history is complete, profit = revenue − carrier cost − expenses |
| `AuthorizationTests` | anonymous → 401; wrong password → 401; `[Theory]` 5 cases of a department reading another department's data → 403; only Administration changes approval policies | ERP-11 |
| `DashboardConsistencyTests` | `Executive_kpis_equal_direct_counts_and_sums_over_the_source_tables`; `[Theory]` drill-down for Delivered / Delayed / InProgress lists exactly the shipments behind the figure | ERP-14 – the KPIs are compared with queries written directly against `IApplicationDbContext`, not with the reporting code |
| `WarehouseRulesTests` | capacity exceeded → 422; stock below zero → 422 | business rules enforced end-to-end, not only in the domain |
| `CarrierAdapterTests` | `A_new_carrier_provider_is_used_without_changing_the_procurement_workflow` | ERP-15 – a second `ICarrierGateway` is registered with `ConfigureTestServices`; the unchanged procurement flow uses its quote |

9 test methods, 16 test cases.

Next candidates (not implemented): approval policy selection by amount at the boundary (49,999 / 50,000), duplicate outbox
delivery, audit old/new values, database constraint violations, concurrent dispatch (409).

---

## 6. Automated test results

The tests could not be executed while writing this report (no .NET SDK in the documentation environment). CI runs them on every
push (`.github/workflows/ci.yml`, see `Setup_and_Deployment.md` §8) and attaches the `.trx` files. Locally:

```bash
dotnet test ShipmentERP.slnx --logger "trx;LogFileName=test-results.trx" --collect:"XPlat Code Coverage"
```

| Project | Tests | Passed | Failed | Skipped | Duration |
|---|---|---|---|---|---|
| ShipmentERP.ArchitectureTests | 6 | _to fill_ | | | |
| ShipmentERP.UnitTests | 80 | _to fill_ | | | |
| ShipmentERP.IntegrationTests | 16 | _to fill_ | | | |
| **Total** | **102** | | | | |

| Run | Date | Commit | Result |
|---|---|---|---|
| Local | _to fill_ | _to fill_ | _to fill_ |
| GitHub Actions | _to fill_ | _to fill_ | _to fill_ |
| Postman / newman (61 requests) | _to fill_ | _to fill_ | _to fill_ |

Attach `TestResults/*.trx`, the coverage report, a screenshot of the green CI run and the newman summary to the submission.
