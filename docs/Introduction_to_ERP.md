# Introduction to ERP Systems

> Part 1 of Task 9 – ERP research and the ShipmentERP prototype.
> Research date: 1 December 2026.

This document explains what an ERP system is, why companies use one, and the core concepts (modules, shared data, workflows, master data, integration) that the ShipmentERP prototype is built on. Where a concept is implemented in the prototype, the section ends with a short **"In ShipmentERP"** note.

### Coverage of the Part 1 questions

| Question from the task | Section |
|---|---|
| What is an ERP system? | [1](#1-what-is-an-erp-system) |
| Why do companies need ERP instead of separate disconnected applications? | [2](#2-why-do-companies-need-erp-instead-of-separate-applications) |
| How does ERP connect different departments? | [3](#3-how-does-erp-connect-different-departments) |
| What is the difference between ERP, CRM, SCM, HRMS, and BI? | [4](#4-erp-vs-crm-vs-scm-vs-hrms-vs-bi) |
| What are ERP modules and how do they share data? | [5](#5-erp-modules-and-how-they-share-data) |
| What is the role of a centralized database? | [6](#6-the-role-of-a-centralized-database) |
| What are ERP workflows, approvals, and business processes? | [7](#7-erp-workflows-approvals-and-business-processes) |
| What is master data and why is it important? | [8](#8-what-is-master-data-and-why-is-it-important) |
| What is ERP integration with external vendors and third-party services? | [9](#9-erp-integration-with-external-vendors-and-third-party-services) |
| What are the challenges of implementing and maintaining ERP systems? | [10](#10-challenges-of-implementing-and-maintaining-erp) |
| What makes ERP different from a collection of CRUD modules? (Part 11 discussion question) | [11](#11-what-makes-erp-different-from-a-collection-of-crud-modules) |
| ERP as a business concept / software product / collection of integrated modules | [12](#12-three-meanings-of-erp) |

---

## 1. What is an ERP system?

**Enterprise Resource Planning (ERP)** is a system that runs a company's core business processes – sales, purchasing, inventory, operations, finance, HR – on **one shared set of data** and **one set of business rules**, so that every department works on the same records instead of keeping its own copy.

The key idea is not "many features in one product". The key idea is that:

1. a business event is recorded **once** (for example, *"the shipment was delivered"*),
2. every department that cares about it sees it **immediately** (Operations closes the job, Finance can invoice, Management sees revenue), and
3. the system **enforces the process** (you cannot invoice a shipment that was never delivered; a large purchase order cannot be sent before it is approved).

A useful one-line definition: **ERP = shared data + shared processes + shared rules across departments.**

---

## 2. Why do companies need ERP instead of separate applications?

Before ERP, a typical company runs a spreadsheet for sales, a separate accounting package, a warehouse tool and an HR system. Each one works on its own, but together they cause the same problems over and over:

| Problem with disconnected applications | Example in a shipment company | What ERP changes |
|---|---|---|
| **Duplicate data entry** | The customer's address is typed in Sales, again in Operations, again in Finance | The customer is created once; every module references the same record |
| **Inconsistent data** | Sales has the new address, Finance still invoices the old one | One master record, so there is nothing to get out of sync |
| **No end-to-end visibility** | Nobody can answer "which delivered shipments are not invoiced yet?" without exporting and merging files | The question is one query, because shipments and invoices live in the same database |
| **Process gaps** | A carrier is booked before the purchase is approved | Workflows and approvals are enforced by the system, not by email |
| **Slow, manual reporting** | Monthly profit per customer takes days of spreadsheet work | Reports and dashboards read live transactional data |
| **Weak control and audit** | Nobody knows who changed a price or a status | Every important change is logged with user and time |
| **Integration cost grows quadratically** | Every new tool needs an interface to every other tool | Modules share one data model; external systems connect to one platform |

**In short:** separate tools optimise individual departments; ERP optimises the **company as a whole**.

---

## 3. How does ERP connect different departments?

Departments are connected in three ways:

1. **Shared master data** – customers, vendors, employees, items, warehouses exist once and are referenced everywhere.
2. **Document flow** – one department's output document is the next department's input document. Each document keeps a link to the one it came from, so the whole chain is traceable.
3. **Business events** – when something important happens in one module, the system notifies or triggers the modules that depend on it.

The order-to-cash chain of a shipment company shows all three:

```mermaid
flowchart LR
    A[Shipment request<br/>Sales] --> B[Quotation<br/>Sales]
    B -->|approved| C[Sales order<br/>Sales]
    C --> D[Shipment<br/>Operations]
    D --> E[Purchase order to carrier<br/>Procurement]
    D --> F[Dispatch<br/>Warehouse]
    F --> G[Delivery confirmation<br/>Operations]
    G --> H[Customer invoice<br/>Finance]
    E --> I[Vendor invoice & payment<br/>Finance]
    H --> J[Revenue, cost, profit<br/>Management BI]
    I --> J
```

Every arrow is a **link between records**, not a re-typed document. That is why Management can drill down from "profit this month" to a single shipment, its sales order, the carrier's invoice and the delivery confirmation.

> **In ShipmentERP:** the prototype implements this chain. Each document stores the id of its source (`Quotation.ShipmentRequestId`, `SalesOrder.QuotationId`, `Shipment.SalesOrderId`), and cross-department reactions are triggered by domain events such as `ApprovalRequestApproved` → quotation approved → `QuotationApproved` → sales order created automatically.

---

## 4. ERP vs CRM vs SCM vs HRMS vs BI

These terms are often mixed up. They overlap, but each has a different centre of gravity.

| System | Main question it answers | Typical users | Core records | Relationship to ERP |
|---|---|---|---|---|
| **ERP** – Enterprise Resource Planning | *How does the whole company run its transactions consistently?* | All departments | Orders, stock, invoices, payments, journal entries | The transactional backbone |
| **CRM** – Customer Relationship Management | *How do we win and keep customers?* | Sales, marketing, customer service | Leads, opportunities, contacts, activities, cases | Front office. Often a module of ERP or a separate system integrated with it |
| **SCM** – Supply Chain Management | *How do goods and materials flow, as cheaply and reliably as possible?* | Planning, procurement, warehouse, transport | Forecasts, supply plans, shipments, routes, loads | Overlaps ERP inventory and purchasing, adds planning and optimisation (for example, a TMS or WMS) |
| **HRMS** – Human Resource Management System | *Who works here, in which role, and what do we owe them?* | HR, managers, employees | Employees, positions, attendance, leave, payroll | Feeds people and cost data into ERP |
| **BI** – Business Intelligence | *What is happening, and why?* | Management, analysts | Aggregated facts and dimensions | Reads data from ERP (and others) to analyse it. It does not create transactions |

A simple way to remember it:

- **ERP records** what happened.
- **CRM** focuses on the customer *before and after* the sale.
- **SCM** optimises *how goods move*.
- **HRMS** manages *people*.
- **BI** *explains* the numbers produced by all of them.

Modern ERP suites usually include CRM, SCM, HR and reporting modules, but specialised products still exist when a department needs deeper functionality, for example a dedicated Transportation Management System for a large carrier.

---

## 5. ERP modules and how they share data

A **module** is a functional area of the ERP – Sales, Purchasing, Inventory, Finance, HR and so on. Modules are packaged separately so a company can license, configure and roll them out step by step, but they are **not separate applications**. They share data in three main ways:

| Mechanism | What it means | Example |
|---|---|---|
| **Shared master data** | Modules reference the same customer, vendor, item or employee record | Sales order, shipment and invoice all point to customer `C-1001` |
| **Document references** | A document in one module is created from, and linked to, a document in another | The customer invoice references the shipment it bills |
| **Posting** | Operational modules post their financial effect into accounting automatically | Approving a vendor invoice creates the accounts-payable entry without anyone re-typing it |
| **Events and workflows** | A status change in one module triggers work in another | "Delivered" makes the shipment available for invoicing |

**Module boundaries still matter.** Each module **owns** its data: only Sales changes a quotation, only Finance posts a journal entry. Other modules read that data or react to its events, but they do not edit it directly. This is what keeps a large ERP maintainable.

> **In ShipmentERP:** modules are folders inside a modular monolith (Sales, Shipments, Approvals, …). Each module has its own SQL schema (`sales`, `ops`, `approval`, …), so table ownership is explicit even though there is one database. Architecture tests prevent layers from depending on each other in the wrong direction.

---

## 6. The role of a centralized database

The centralized database is what makes ERP "one system" instead of a bundle of tools. It provides:

1. **A single source of truth.** There is one current value for a customer's credit limit or a shipment's status.
2. **Referential integrity.** Foreign keys guarantee that an invoice cannot reference a customer that does not exist.
3. **Transactions across modules.** Creating a shipment and marking its sales order "in fulfilment" either both succeed or both fail. The system never ends up half-updated.
4. **Consistent reporting.** Reports and dashboards read the same data the business used, so the numbers match the documents.
5. **Central security and audit.** Access rules and change history are defined once for all departments.

**Centralized does not have to mean one physical database server forever.** Large ERP vendors run multi-tenant cloud databases, and a growing company may later split a module into its own service. What matters is that there is **one authoritative owner for each piece of data** and **one consistent model** of the business.

> **In ShipmentERP:** one SQL Server database, one schema per module, foreign keys and check constraints for integrity (for example `[PlannedDeliveryDate] >= [PlannedPickupDate]`), and a transactional outbox so that events are only published if the business change was committed.

---

## 7. ERP workflows, approvals and business processes

- A **business process** is the end-to-end way the company gets something done, for example *order-to-cash*, *procure-to-pay* or *hire-to-retire*.
- A **workflow** is how the ERP executes a process: the sequence of steps, the statuses each document goes through, who performs each step and what is checked before moving on.
- An **approval** is a workflow step where a responsible person must accept or reject a document before it can continue.

Good ERP workflows share four characteristics:

| Characteristic | Meaning | Example |
|---|---|---|
| **Explicit lifecycle** | Each document has defined statuses and allowed transitions | A shipment cannot jump from *Created* to *Delivered* |
| **Configurable rules** | Who approves what is data, not code | Quotations under 50,000 EGP → Sales Manager; above → General Manager |
| **Segregation of duties** | The person who requests cannot approve their own request | A sales agent cannot approve their own discount |
| **Traceability** | Every decision is recorded with user, time and comment | The approval history shows who rejected the PO and why |

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> PendingApproval: submit
    PendingApproval --> Approved: approver accepts
    PendingApproval --> Rejected: approver rejects (reason required)
    Rejected --> Draft: revise
    Approved --> ConvertedToOrder: becomes a sales order
    ConvertedToOrder --> [*]
```

> **In ShipmentERP:** approval policies are database records (document type, amount range, required role, optional department). The approvals module knows nothing about quotations or purchase orders. It only publishes `ApprovalRequestApproved` / `ApprovalRequestRejected`, and the owning module reacts. That is why the same approval engine can serve Sales, Procurement and Finance.

---

## 8. What is master data and why is it important?

**Master data** describes the *things* the business deals with. It is relatively stable and is reused by many transactions:

| Master data | Owned by | Used by |
|---|---|---|
| Customers and contacts | Sales & CRM | Operations, Finance, BI |
| Vendors and carriers | Vendor management | Procurement, Operations, Finance |
| Employees, departments, positions | HR | Operations (drivers), Administration (users), approvals |
| Warehouses and items | Warehouse | Operations, Procurement, Finance |
| Chart of accounts, tax codes, currencies | Finance | All modules that post financial effects |

**Transactional data** describes *events* that use master data: quotations, orders, shipments, invoices, payments.

Master data is important because **every transaction inherits its quality**. A wrong vendor bank account means a wrong payment. A duplicated customer splits that customer's revenue across two records in every report. A driver's expired licence should block an assignment. For this reason ERP projects spend significant effort on **master data governance**:

- one owner per master data type,
- validation rules (unique codes, required fields, valid formats),
- approval of new records where risk is high (for example, new vendors),
- no copies in other modules – other modules store a **reference** (the id), never a duplicate.

**Document snapshots are not duplication.** A sales order stores the agreed route and price at the moment of agreement. That is a legal and commercial fact of the document, not a second copy of the master record. The difference matters in a design review.

> **In ShipmentERP:** `Customer`, `Vendor` and `Employee` exist once. An internal `Driver` stores only the employee id and takes the name from HR. New vendors start as *PendingApproval* and cannot receive orders until approved.

---

## 9. ERP integration with external vendors and third-party services

No ERP works alone. Typical integrations for a shipment company:

| Integration | Direction | Purpose |
|---|---|---|
| Carrier / shipping APIs | ERP ↔ carrier | Book transport, get rates, receive tracking events |
| Email / SMS providers | ERP → provider | Notify customers of status changes and delivery |
| Payment gateways | ERP ↔ gateway | Collect customer payments, receive confirmations |
| Banks | ERP ↔ bank | Payment files, bank statements, reconciliation |
| Maps / geolocation | ERP → provider | Distances, routes, ETAs |
| Tax authority (e-invoicing) | ERP → authority | Legal invoice submission (in Egypt, the ETA e-invoice system) |
| Vendor portals / EDI | ERP ↔ vendor | Purchase orders, invoices, confirmations |

Common integration styles:

- **APIs (REST/OData/SOAP)** for real-time, request/response calls.
- **Webhooks and events** for "tell me when something happens".
- **File and batch interfaces (CSV, EDI, bank formats)** for high-volume or legacy partners.
- **Integration platforms / middleware** (for example SAP Integration Suite, Oracle Integration Cloud, Infor ION, Azure Logic Apps) to transform and route messages centrally.

Design principles that apply regardless of style:

1. **Never call a third party directly from business logic.** Business code talks to an interface (an *adapter*). The adapter talks to the provider. Changing provider must not change the business workflow.
2. **Assume the provider will fail.** Use retries, timeouts, idempotency keys and a queue or outbox, so an outage delays a notification instead of losing it.
3. **Keep a record of every exchange** for troubleshooting and audit.

> **In ShipmentERP:** the task requires at least two provider adapters (for example carrier API and email). They will be implemented behind interfaces with mock implementations, and test ERP-15 checks that adding a new carrier adapter does not change existing workflows.

---

## 10. Challenges of implementing and maintaining ERP

ERP projects are known for running over time and budget. Most of the causes are organisational rather than technical:

| Challenge | Why it happens | Typical mitigation |
|---|---|---|
| **Unclear or changing scope** | Every department wants its current way of working reproduced | Agree on standard processes first; phase the rollout |
| **Over-customization** | Custom code for every exception makes upgrades slow and risky | Prefer configuration; keep custom code in clean, separate extensions |
| **Poor data migration** | Legacy data is incomplete, duplicated or inconsistent | Clean and de-duplicate master data before migration; run trial migrations |
| **User resistance** | New system means new habits and visible accountability | Involve key users early; train by role; keep management sponsorship visible |
| **Integration complexity** | Many legacy and partner systems must keep working | Inventory all interfaces early; use a middleware/event approach |
| **Skills shortage** | Platform-specific consultants are expensive and scarce | Budget for partners and for internal capability building |
| **Cost beyond licences** | Implementation, data, training, testing and support often exceed licence cost | Plan total cost of ownership (TCO), not licence price |
| **Ongoing maintenance** | Cloud ERPs update several times a year; regulations and tax rules change | Automated regression tests; a permanent ERP team after go-live |
| **Performance and scale** | Reporting directly on transactional tables slows the system | Aggregated/reporting models, indexing, read replicas |

---

## 11. What makes ERP different from a collection of CRUD modules?

A set of screens that create, read, update and delete customers, orders and invoices is **not** an ERP, even if it covers every department. The task's first implementation rule says the same: *"Do not build isolated CRUD modules and call them an ERP."*

| Collection of CRUD modules | ERP |
|---|---|
| Each module has its own copy of customers, vendors, employees | **One master record**, referenced by every module |
| Any field can be edited at any time | Documents follow a **lifecycle**; only allowed transitions are possible (a delivered shipment cannot go back to "Created") |
| Users move data between modules by hand (re-typing, exports) | **Documents are created from other documents** (quotation → sales order → shipment → invoice) and keep the link |
| No rules about who may do what beyond "can edit the table" | **Business rules and approvals** enforced by the system (amount limits, roles, segregation of duties) |
| Changes in one module are invisible to others until someone tells them | **Events trigger downstream work** (approval → order created; delivery → ready for invoicing) |
| Reports are built by merging exports | **Cross-department reporting** from one consistent database |
| No history of changes | **Audit trail** of every important business action |

A practical test: *if you delete the user interface, does the system still know and enforce the business process?* In a CRUD application the process exists only in people's heads. In an ERP it lives in the domain model, the workflows and the rules.

> **In ShipmentERP:** business rules live in the Domain layer (for example the shipment state machine and `SalesOrder.CreateFromQuotation`, which refuses non-approved quotations). Controllers only translate HTTP into commands, and an architecture test fails the build if a controller touches the database directly.

---

## 12. Three meanings of "ERP"

The word ERP is used in three different senses. Being precise about which one is meant avoids a lot of confusion in requirements and interviews.

### 12.1 ERP as a business concept

ERP is a **management approach**: plan and run all company resources – money, people, materials, capacity – as one integrated system, driven by shared data and standard processes. In this sense ERP is independent of any software. A company "does ERP" when its departments follow one end-to-end process model and agree on one version of the truth.

*Key words: integration, standard processes, single source of truth, company-wide optimisation.*

### 12.2 ERP as a software product

ERP is a **commercial or open-source application** that implements the concept: SAP S/4HANA, Oracle Fusion Cloud ERP, Microsoft Dynamics 365, Odoo, ERPNext, Infor CloudSuite. In this sense ERP is something a company **buys or subscribes to, configures and implements**, with a vendor, a licence model, a technology stack, a release cycle and a partner ecosystem.

*Key words: vendor, licence, deployment model, configuration, upgrades.*

### 12.3 ERP as a collection of integrated business modules

ERP is an **architecture**: a set of functional modules (Finance, Sales, Inventory, Procurement, HR, …) that each own their part of the business but share master data, documents and events. In this sense the question is **how the modules are bounded and how they communicate**.

*Key words: module boundaries, shared master data, document flow, events, data ownership.*

### How the three meanings fit together

| Meaning | Answers the question | Example in this task |
|---|---|---|
| Business concept | *Why* integrate? | Sales, Operations, Procurement and Finance must work on one shipment lifecycle |
| Software product | *With what* do companies integrate? | Part 2: comparison of SAP, Oracle, Dynamics 365, Odoo, ERPNext and Infor |
| Integrated modules | *How* is integration built? | Parts 6–8: ShipmentERP modular monolith, schemas per module, domain events, approval engine |

---

## 13. Summary

- ERP is about **shared data, shared processes and shared rules** across departments. It is not a set of CRUD screens: documents have lifecycles, are created from each other, follow approvals and leave an audit trail.
- It replaces disconnected tools to remove duplicate data, process gaps and slow reporting.
- Departments connect through **master data**, **document flow** and **business events**.
- CRM, SCM, HRMS and BI are specialised neighbours. ERP is the transactional backbone they connect to.
- A centralized database gives integrity, cross-module transactions and consistent reporting.
- Workflows and approvals must be **explicit, configurable and traceable**.
- Master data has **one owner** and is **referenced, never copied**.
- External services are reached through **adapters**, designed for failure.
- Most ERP failures are caused by scope, data and people, not by technology.

The ShipmentERP prototype applies each of these principles to a fictional shipment and logistics company. The product research in `ERP_Products_Research.md` explains which commercial ERP was used as the reference design and why.
