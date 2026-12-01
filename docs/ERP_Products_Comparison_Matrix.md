# ERP Products Comparison Matrix

> Part 2 of Task 9. Research date: **1 December 2026**.
> Detailed findings and source links are in `ERP_Products_Research.md` (source ids such as `[S7]` refer to that document's source list). Pros and cons are in `ERP_Pros_and_Cons.md`.

## Legend

| Symbol | Meaning |
|---|---|
| ●●● | Strong, native capability in the standard product |
| ●● | Good capability, or available through the vendor's own add-on product |
| ● | Basic capability, or needs partner apps / custom development |
| — | Not offered |

The capability **descriptions** in each cell are verified facts from the research. The **symbols** (strength ratings) are **our evaluation**.

For Microsoft, the column covers two different products: **F&SCM** (Finance & Supply Chain Management, for mid-size/large companies) and **BC** (Business Central, for SMBs). Where they differ, both are shown.

---

## 1. Required comparison matrix

All 15 criteria rows required by the task are included, in the task's order: target market, cloud support, on-premises support, finance, HR, inventory, procurement, sales, shipment/logistics, CRM, BI/reporting, APIs/integrations, customization, pricing model, implementation complexity. Six products are compared (the task requires at least five).

| Criteria | SAP S/4HANA | Oracle Fusion Cloud ERP | Microsoft Dynamics 365 (F&SCM / BC) | Odoo | ERPNext | Infor CloudSuite |
|---|---|---|---|---|---|---|
| **Target market** | Large and upper-mid enterprises, multinationals | Large and mid-to-large, finance-led enterprises | F&SCM: mid-size to large. BC: small and medium | Small and medium businesses, growing into mid-market | Small and medium businesses, cost-sensitive, developer-led | Mid-size to large companies in specific industries (distribution, manufacturing, F&B, fashion …) |
| **Cloud support** | ●●● Public cloud (SAP Cloud ERP) and private cloud (SAP Cloud ERP Private) [S1][S2] | ●●● SaaS only on OCI, quarterly updates [S11] | ●●● Microsoft-managed on Azure (F&SCM and BC) | ●●● Odoo Online (SaaS) and Odoo.sh (PaaS) [S26] | ●●● Frappe Cloud, priced by compute [S31] | ●●● Multi-tenant SaaS on AWS [S37] |
| **On-premises support** | ●●● Yes, two-year releases, maintained until at least 2040 [S3][S4] | — Not for Fusion (customers stay on EBS/JDE) [S11] | ●● F&SCM "Local Business Data" [S21]. BC fully on-premises [S25] | ●●● Yes, Enterprise requires Custom plan; Community is free [S26] | ●●● Yes, free self-hosting (GPLv3) [S31][S32] | ● Cloud-first; some underlying ERPs still on-premises |
| **Finance** | ●●● Universal Journal, controlling, multi-GAAP | ●●● Core strength: GL, AP/AR, EPM, compliance | ●●● F&SCM full finance. ●● BC solid SMB finance | ●● Full accounting, localisations through apps | ●● Full accounting, multi-company, fewer localisations | ●● Industry-specific finance in each CloudSuite |
| **HR** | ●● Via separate SAP SuccessFactors suite | ●● Via separate Oracle Fusion HCM pillar | ●● HR in F&SCM. ● BC: basic employee records | ●●● Native: Employees, Attendance, Time Off, Payroll, Fleet | ●● Via the Frappe HR app (free) | ●● Via separate Infor HCM |
| **Inventory** | ●●● Inventory and Extended Warehouse Management | ●●● Inventory and Warehouse Management [S15] | ●●● F&SCM inventory and WMS. ●● BC warehouse management [S18] | ●●● Multi-warehouse, routes, barcode | ●● Stock, warehouses, batches, serials | ●●● Strong in distribution, optional WMS [S39] |
| **Procurement** | ●●● Sourcing & procurement, Ariba integration | ●●● Core strength (Procurement cloud) | ●●● F&SCM. ●● BC purchasing and payables [S18] | ●● Purchase, vendor bills, approvals | ●● Buying, supplier quotations, purchase orders | ●● Purchasing per CloudSuite |
| **Sales** | ●●● Order-to-cash, pricing, credit management | ●● Order management in Fusion SCM; CX separate | ●●● F&SCM sales orders. ●● BC sales and marketing [S18] | ●●● Quotations, sales orders, subscriptions, eCommerce | ●● Quotations, sales orders, pricing rules | ●● Sales Hub, CPQ add-on [S39] |
| **Shipment / Logistics** | ●●● Embedded TM: freight orders, carrier selection, tendering, settlement [S7]; LSP forwarding components [S42] | ●●● OTM and GTM for shippers and LSPs [S14]; part of Fusion Cloud Logistics [S15] | ●● F&SCM Transportation Management: routing, rating, loads, freight bills – shipper-oriented [S24]. ● BC: basic shipping | ● Shipping connectors (DHL, FedEx, UPS, …) for rates and labels [S30]; no TMS | ● Shipment document and Delivery Trip (driver, vehicle, stops, ETA) [S35]; no TMS | ●● Separate Infor WMS, TMS and Logistics Management products [S40] |
| **CRM** | ●● Basic in S/4; full CRM via SAP Sales/Service Cloud | ●● Via separate Oracle CX | ●● Via Dynamics 365 Sales (separate app on Dataverse) | ●●● Native CRM sharing the same database | ●● Native CRM module, plus Frappe CRM app | ● Via separate Infor CRM / Sales Hub |
| **BI / Reporting** | ●●● Embedded CDS analytics on HANA [S43]; SAP Analytics Cloud [S6] | ●●● OTBI, Analytics Publisher, BICC [S13][S45] | ●●● SSRS, financial reporting, Power BI, Data Lake export [S23][S44] | ●● Pivot/graph views, dashboards, live spreadsheets [S27] | ● Report builder, query/script reports, dashboards | ●● Birst analytics, Data Fabric [S38][S39] |
| **APIs / Integrations** | ●●● OData/SOAP/events in SAP Business Accelerator Hub; BTP Integration Suite [S5][S6] | ●●● REST APIs, FBDI, BICC, Oracle Integration Cloud [S12][S14] | ●●● Data entities via OData, custom services, Data Management Framework [S22] | ●● JSON-2 API since v19; external API only on Custom plan [S28] | ●●● Automatic REST API for every DocType, webhooks | ●● ION integration and API Gateway [S38][S39] |
| **Customization** | ●● Key-user tools, ABAP Cloud, side-by-side on BTP; clean-core limits [S5][S6] | ●● Visual Builder Studio, flexfields, APEX/OCI side-by-side [S13] | ●● X++ extensions (F&SCM), AL extensions (BC), Power Platform [S25] | ●●● Studio (no-code) and Python modules on open source [S26] | ●●● Custom DocTypes, scripts, Python apps; MIT framework [S32] | ● Low-code on Infor OS / Mongoose; no core changes in multi-tenant SaaS |
| **Pricing model** | Subscription; FUE metric (private), per user/month (public, since 2025); no public prices [S8][S9] | SaaS per user/month per module; analysts report ~USD 175–625 [S11] | Per user/month: Finance or SCM USD 210 (Premium 300); BC USD 80 / 110; base + attach [S16]–[S20] | Per user/month: Standard USD 31.10, Custom USD 46.70 (US list, promo first year); Community free [S26] | Free licence (GPLv3); hosting from USD 10/month, no per-user fee [S31] | Subscription units under contract; no public prices [S41] |
| **Implementation complexity** | Very high | High | F&SCM: high. BC: low–medium | Low–medium | Low–medium | Medium–high |

*Implementation complexity is our evaluation (see the product sections in `ERP_Products_Research.md`).*

---

## 2. Technical comparison

| Aspect | SAP S/4HANA | Oracle Fusion Cloud ERP | Dynamics 365 F&SCM / BC | Odoo | ERPNext | Infor CloudSuite |
|---|---|---|---|---|---|---|
| Database | SAP HANA (in-memory) | Oracle Database on OCI | Azure SQL / SQL Server | PostgreSQL | MariaDB [S33] | Vendor-managed on AWS |
| Main language | ABAP (ABAP Cloud, RAP) [S5] | Java-based platform; extensions in Visual Builder (JavaScript), APEX (PL/SQL) | X++ (F&SCM), AL (BC) [S25] | Python, JavaScript (OWL) | Python, JavaScript (Frappe) [S33] | Proprietary engines (M3, LN, SyteLine, SX.e) + Infor OS |
| UI | SAP Fiori | Redwood | HTML5 web client | OWL web client, mobile apps | Frappe desk UI | Infor OS portal and workspaces |
| Update cadence | On-premise release every 2 years, 7 years maintenance [S3]; cloud more often | Mandatory quarterly updates [S11] | Continuous service updates in the cloud | One major version per year (Odoo 20: Sept 2026) [S27] | Major versions roughly yearly (v16 current) [S34] | Continuous multi-tenant updates |
| Source code access | Closed | Closed | Closed (partners can read F&SCM application code for extension) | Community open source (LGPL); Enterprise source available to customers | Fully open source (GPLv3) [S32] | Closed |
| Multi-tenant SaaS | Public edition | Yes | Yes | Odoo Online | Frappe Cloud shared Sites | Yes |
| Integration style | OData, SOAP, events, BTP | REST, file-based import, OIC | OData, data entities, custom services | JSON-2 (REST-like JSON over HTTP) [S28] | REST per DocType, webhooks | ION documents and workflows, API Gateway |
| Entry cost for a 10-user company (licence only, our estimate from list prices) | Not published; enterprise-scale contracts | Not published; analysts report minimum user counts [S11] | BC Essentials: 10 × 80 = USD 800/month | Standard: 10 × 31.10 = USD 311/month (Community: 0) | Licence 0; hosting from USD 10/month | Not published |

---

## 3. Weighted fit for our fictional shipment company (our evaluation)

**Scenario:** a small-to-medium shipment and logistics company (around 30–80 users, one country, own drivers plus subcontracted carriers) that needs Sales, Operations, Warehouse, Procurement, Finance, HR and management dashboards connected.

**Scoring:** each product is scored 1 (weak) to 5 (strong) per criterion. Weighted score = Σ(weight × score) ÷ 5, so the maximum is 100. For Microsoft, Business Central is scored, because F&SCM is oversized and over budget for this scenario.

| Criterion | Weight | SAP | Oracle | D365 BC | Odoo | ERPNext | Infor |
|---|---:|---:|---:|---:|---:|---:|---:|
| Logistics / shipment fit | 20 | 5 | 5 | 2 | 2 | 2 | 4 |
| Breadth of integrated departments | 15 | 5 | 5 | 4 | 5 | 4 | 4 |
| Cost for an SME (licence + hosting) | 15 | 1 | 1 | 3 | 4 | 5 | 2 |
| Customization and openness | 15 | 2 | 3 | 3 | 5 | 5 | 2 |
| BI and reporting | 10 | 5 | 4 | 5 | 3 | 2 | 4 |
| Implementation effort for an SME (5 = easiest) | 10 | 1 | 1 | 4 | 4 | 4 | 2 |
| Workflows and approvals | 10 | 5 | 5 | 4 | 3 | 4 | 4 |
| Developer fit for our .NET team | 5 | 1 | 2 | 4 | 3 | 3 | 2 |
| **Weighted score (out of 100)** | **100** | **67.0** | **69.0** | **68.0** | **73.0** | **73.0** | **62.0** |

**How to read the result:**

- **Odoo and ERPNext tie at 73.** Both lose points only on logistics depth (no TMS) and BI. Their cost, breadth and openness fit an SME best. We choose **Odoo** as the reference model because of its larger ecosystem, its native HR and CRM apps, and a document flow that matches our end-to-end scenario (see section 7.6 of `ERP_Products_Research.md`).
- **SAP and Oracle** have the best logistics functionality, but cost and implementation effort make them unrealistic for this company size. With weights for a **large** logistics provider (higher logistics weight, low cost weight), they would rank first.
- **Dynamics 365 Business Central** is a solid middle option with the best BI story for SMEs (Power BI), but it is closed source, has no TMS, and costs 2.5–3.5 times Odoo Standard per user.
- **Infor** fits large distributors in its target industries better than a small shipment company.

**Sensitivity check:** in a large-3PL scenario, *Logistics / shipment fit* is raised from 20 to 35 and *Cost for an SME* lowered from 15 to 0 (other weights unchanged, total still 100). The ranking becomes **Oracle 81, SAP 79, Infor 68, Odoo 67, BC 65, ERPNext 64**. This confirms the recommendation in section 7.3 of the research: **SAP/Oracle for large logistics providers, Odoo/ERPNext for SMEs.** (Oracle edges SAP here only because of a one-point difference in customization; both are strong choices.)

---

## 4. Main differences between SAP, Oracle, Dynamics 365, Odoo and ERPNext

This is a short answer to the Part 11 discussion question *"What are the main differences between SAP, Oracle, Dynamics 365, Odoo, and ERPNext?"*. Infor is included for completeness. The facts come from the research document; the "in one sentence" row is our evaluation.

| | SAP S/4HANA | Oracle Fusion Cloud ERP | Dynamics 365 | Odoo | ERPNext | Infor CloudSuite |
|---|---|---|---|---|---|---|
| **Philosophy** | One standard global enterprise core; "clean core" plus extensions on BTP [S6] | Finance-first, SaaS-only, always on the latest quarterly release [S11] | Two ERPs (BC, F&SCM) inside the Microsoft cloud and Power Platform | Modular open-core apps on one database, start small and add apps | Fully open-source, metadata-driven framework, no per-user fee | Industry-specific suites on one AWS platform [S36][S37] |
| **Strongest at** | Breadth, scale, embedded transport management [S7] | Finance, procurement, OTM logistics [S14] | Microsoft integration, Power BI, published prices [S16]–[S18] | Breadth per cost for SMBs, customization [S26] | Zero licence cost, fast development [S31][S32] | Vertical depth (distribution, manufacturing) [S39] |
| **Weakest at** | Cost and complexity | No on-premise, quarterly testing load [S11] | Two code bases; shipper-oriented TMS [S24] | No TMS; key features only in Custom plan [S26][S28] | Small ecosystem, basic BI | No public prices, smaller developer community [S41] |
| **How you customize** | ABAP Cloud, key-user tools, BTP side-by-side [S5] | Visual Builder Studio, APEX, OIC [S13] | X++ / AL extensions, Power Platform [S25] | Studio + Python modules [S26] | DocTypes, scripts, Python apps [S32] | Infor OS / ION, Mongoose [S38] |
| **How you pay** | Negotiated subscription (FUE or per user) [S8][S9] | Per user per module, negotiated [S11] | Published per-user prices [S16]–[S18] | Published per-user prices, free Community [S26] | Free licence, pay for hosting [S31] | Negotiated subscription units [S41] |
| **Database** | SAP HANA | Oracle Database | Azure SQL / SQL Server | PostgreSQL | MariaDB [S33] | Vendor-managed on AWS |
| **In one sentence** | The most complete enterprise ERP, if you can afford it. | The finance and procurement leader, cloud-only. | The natural choice for Microsoft-centric companies. | The best all-round value for SMBs. | The most open and cheapest, for teams that can build. | The specialist for its target industries. |
