# ERP Products Research

> Part 2 of Task 9 – research of well-known ERP products and the final recommendation.
> Research date: **1 December 2026**. Prices are public list prices in USD at that date, exclude tax, implementation and partner fees, and change often.

## How to read this document

The task asks us to *clearly distinguish verified product capabilities from our own evaluation*. Every product section therefore has two kinds of content:

| Marker | Meaning |
|---|---|
| **Verified** + `[S#]` | A fact taken from the vendor's own documentation, price page, or an independent source listed in [Sources](#sources) at the end. |
| **Our evaluation** | Our own judgement, based on the verified facts and on what matters for a shipment and logistics company. Reasonable people can disagree with it. |

Marketing claims (for example "industry-leading" or "x% ROI") are deliberately left out unless they are needed to describe the product's positioning, and then they are labelled as the vendor's claim.

## Products covered

| # | Product | Vendor | Licence type |
|---|---|---|---|
| 1 | SAP S/4HANA (SAP Cloud ERP / SAP Cloud ERP Private) | SAP SE (Germany) | Proprietary, subscription or perpetual (on-premise) |
| 2 | Oracle Fusion Cloud ERP | Oracle (USA) | Proprietary, SaaS subscription only |
| 3 | Microsoft Dynamics 365 (Finance & Supply Chain Management, Business Central) | Microsoft (USA) | Proprietary, subscription (on-premise options exist) |
| 4 | Odoo | Odoo S.A. (Belgium) | Open core: Community (LGPL) + Enterprise (paid) |
| 5 | ERPNext | Frappe Technologies (India) | Open source (GPLv3), no licence fee |
| 6 | Infor CloudSuite | Infor (USA, owned by Koch Industries) | Proprietary, SaaS subscription |

Six products were researched (the task asks for at least five) so that both the large-enterprise tier and the open-source/SME tier are represented by more than one option.

## Coverage of the required research points

The task lists 13 points to investigate for each product. Each product section below covers them under these headings:

| Required point (task text) | Section heading in each product |
|---|---|
| Company and product background | Company background and target market |
| Target market and company size | Company background and target market |
| Deployment options: Cloud, On-Premises, or Hybrid | Deployment options |
| Architecture and technology | Architecture and technology |
| Database and integration capabilities | Database and integration capabilities |
| Available business modules | Business modules |
| Customization and extensibility | Customization and extensibility |
| Reporting and Business Intelligence capabilities | Reporting and BI |
| Third-party integrations and APIs | Third-party integrations and APIs |
| Licensing and pricing model | Licensing and pricing |
| Implementation complexity | Implementation complexity, learning curve and developer experience |
| Learning curve and developer experience | Implementation complexity, learning curve and developer experience |

The required comparison matrix is in `ERP_Products_Comparison_Matrix.md`. Pros and cons (advantages, disadvantages, best use cases, limitations, typical customer profile, reasons to choose, reasons to avoid) are in `ERP_Pros_and_Cons.md`. The six final-recommendation questions are answered in [section 7](#7-final-research-recommendation).

---

## 1. SAP S/4HANA

### Company background and target market

| Item | Summary |
|---|---|
| Company background | SAP was founded in 1972 in Germany and is the largest ERP vendor by revenue. S/4HANA (first released 2015) is the successor of SAP ECC/Business Suite and runs only on SAP's in-memory database HANA. |
| Target market | Large and upper-mid-size enterprises, multinational groups, regulated and asset-heavy industries. |
| Deployment | Public cloud, private cloud, on-premise and hyperscaler hosting. |
| Current naming | SAP Cloud ERP (formerly S/4HANA Cloud Public Edition, sold via *GROW with SAP*) and SAP Cloud ERP Private (formerly S/4HANA Cloud Private Edition, sold via *RISE with SAP*). |

### Deployment options — Verified

- SAP sells two cloud editions. The public edition is sold through the *GROW with SAP* offer and the private edition through *RISE with SAP*. SAP's own training now uses the names *SAP Cloud ERP* and *SAP Cloud ERP Private* for them [S2].
- On-premise S/4HANA is still available, and the vendor states it can be hosted as IaaS on SAP-certified hyperscalers [S1].
- On-premise releases now follow a **two-year release cycle with seven years of mainstream maintenance per release**, starting with release 2023 [S3]. SAP commits to having at least one S/4HANA release in maintenance **until the end of 2040** [S4].
- The public edition is the most standardised option: configuration uses SAP Central Business Configuration and the UI is purely Fiori [S1].

### Architecture and technology — Verified

- **Database:** SAP HANA (in-memory, columnar). S/4HANA does not run on other databases.
- **Application layer:** ABAP. For new development SAP recommends **ABAP Cloud**, which uses the ABAP RESTful Application Programming Model (RAP). ABAP Cloud is mandatory for new public-edition customers since release 2208 and recommended for the private edition since 2022 [S5].
- **UI:** SAP Fiori (SAPUI5), served through OData services.
- **Clean core:** SAP's extensibility guidance is to keep standard code unchanged and to build extensions through released APIs and extension points, either on-stack (ABAP Cloud, key-user tools) or side-by-side on SAP Business Technology Platform (BTP) [S6].

### Database and integration capabilities — Verified

- Released APIs (OData, SOAP, business events) are published in the **SAP Business Accelerator Hub**. Side-by-side extensions are expected to use only these published APIs [S5][S6].
- SAP BTP provides integration (SAP Integration Suite), process automation (SAP Build) and analytics services [S6].

### Business modules — Verified (main lines of business)

Finance, Controlling, Sales, Sourcing & Procurement, Manufacturing, Supply Chain (inventory, warehouse management/EWM, **Transportation Management**), Asset Management, Service, Project System. HR is normally delivered by the separate SuccessFactors suite.

**Transportation Management (relevant to us):** SAP TM runs *embedded* in the same S/4HANA instance. It covers freight units, freight orders, automatic **carrier selection**, **order tendering** to carriers and freight settlement [S7]. SAP's support documentation also lists forwarding orders and forwarding settlement components, which are used by logistics service providers that sell transport [S42].

### Customization and extensibility — Verified

Key-user tools (custom fields, custom logic, custom CDS views), developer extensibility with ABAP Cloud on-stack, and side-by-side extensions on BTP in ABAP, Java or JavaScript (CAP) [S5][S6]. Classic ABAP modifications are only possible in private cloud and on-premise and are not "clean core" [S6].

### Reporting and BI — Verified

Embedded analytics built on Core Data Services (CDS) views directly on HANA, so operational reports read live transactional data – SAP highlights this for embedded TM as well [S43]. SAP Analytics Cloud and SAP BTP analytics services are used for planning and enterprise BI [S6].

### Third-party integrations and APIs — Verified

- APIs: OData, SOAP and business events for S/4HANA are listed in the SAP Business Accelerator Hub [S5].
- Middleware: SAP Integration Suite on BTP for SAP-to-non-SAP integration [S6].
- Marketplace: **SAP Store** lists more than 3,000 SAP and partner solutions, including partner extensions and integration kits for S/4HANA (for example tax engines and contract management) [S46].

### Licensing and pricing — Verified

- The **private edition** is licensed by **Full Use Equivalents (FUE)**: different user types are converted into FUEs by weighting factors [S8].
- In 2025 SAP moved the **public edition** to a **per-user, per-month** model, while the private edition stayed on FUE [S9].
- SAP does **not publish list prices**. Prices are negotiated per contract.

### Implementation complexity, learning curve and developer experience — Our evaluation

- **Implementation complexity: Very high.** Typical projects need a certified SAP partner, a dedicated business-process team and many months. Public edition projects are shorter because the process scope is fixed.
- **Learning curve: Steep.** ABAP, RAP, CDS, Fiori and BTP are a separate technology world. The skills are specialised and do not transfer to .NET without effort.
- **Strength for logistics:** the strongest standard coverage of transport planning, carrier selection, tendering and freight settlement among the products researched.

---

## 2. Oracle Fusion Cloud ERP

### Company background and target market

| Item | Summary |
|---|---|
| Company background | Oracle (founded 1977) built Fusion Applications as the cloud successor of E-Business Suite, PeopleSoft and JD Edwards. Fusion Cloud ERP is Oracle's flagship SaaS ERP. |
| Target market | Large and mid-to-large enterprises, especially finance-led organisations. Independent analysts describe it as not suited for small businesses [S11]. |
| Deployment | SaaS only, on Oracle Cloud Infrastructure (OCI). |

### Deployment options — Verified

- Delivered **exclusively as SaaS on OCI**, with a shared multitenant architecture and **mandatory quarterly updates** [S11].
- No on-premise version of Fusion Cloud ERP. Customers who need on-premise stay on E-Business Suite or JD Edwards.

### Architecture and technology — Verified

- Runs on the Oracle Database on OCI.
- UI moving to Oracle's **Redwood** design system.
- Extensions are built with **Oracle Visual Builder Studio** (page extensions), application composer-style configuration, and Oracle APEX / Oracle Integration Cloud on OCI for side-by-side apps [S13].

### Database and integration capabilities — Verified

- Comprehensive **REST APIs** for create/read/update/delete of business objects, plus **File-Based Data Import (FBDI)** and **BI Cloud Connector (BICC)** for high-volume data in and out [S12].
- **Oracle Integration Cloud (OIC)** provides prebuilt integration flows, including Fusion SCM ↔ Transportation Management templates [S14].

### Business modules — Verified

Financials, Procurement, Project Portfolio Management, Risk & Compliance, Enterprise Performance Management (EPM), plus the separate but integrated Fusion **SCM**, **HCM** and CX pillars.

**Logistics (relevant to us):** Oracle Fusion Cloud Logistics includes **Oracle Transportation Management (OTM)**, **Global Trade Management (GTM)** and **Warehouse Management** [S15]. Oracle's OTM data sheet states that it serves both shippers and **logistics service providers (LSPs)**, and lists carrier performance by lane, bills of lading and commercial documents [S14].

### Customization and extensibility — Verified

Configuration through setup tasks, flexfields and application composer, page extensions with Visual Builder Studio, report changes with BI tools, and side-by-side apps on OCI that call Fusion REST APIs [S13].

### Reporting and BI — Verified

Embedded **Oracle Transactional Business Intelligence (OTBI)** for real-time ad-hoc analysis and **Oracle Analytics Publisher (BI Publisher)** for formatted documents and reports, both usable with custom business objects [S13][S45]. **BI Cloud Connector (BICC)** extracts bulk data for external warehouses [S45]. Oracle additionally sells Fusion Data Intelligence, a packaged analytics warehouse (general knowledge, not verified in detail here).

### Third-party integrations and APIs — Verified

- APIs: REST APIs for Fusion business objects, file-based import (FBDI) and bulk export (BICC) [S12].
- Middleware: Oracle Integration Cloud with prebuilt flows and integration recipes [S14].
- Marketplace: the **Oracle Cloud Marketplace** lists SaaS integrations, and since October 2025 the **Fusion Applications AI Agent Marketplace** offers more than 100 partner-built agents that are deployed inside Fusion applications [S47].

### Licensing and pricing — Verified

- Annual SaaS subscription, priced **per user per month and per module**, with no perpetual licence [S11].
- Oracle publishes a global price list [S10], but independent analyses report figures from about **USD 175 to 625 per user per month depending on module and user type**, and real contracts are negotiated [S11]. We therefore treat these numbers as indicative only.

### Implementation complexity, learning curve and developer experience — Our evaluation

- **Implementation complexity: High.** SaaS removes infrastructure work, but finance and procurement design, data migration and quarterly regression testing still require experienced partners.
- **Learning curve: Medium–steep.** Low-code tools (Visual Builder, APEX) are approachable, but the domain model is large and Oracle-specific.
- **Strength:** finance, procurement, compliance, and OTM for complex multi-modal transport networks.

---

## 3. Microsoft Dynamics 365

### Company background and target market

| Item | Summary |
|---|---|
| Company background | Microsoft entered the ERP market by acquiring Great Plains (2001) and Navision (2002, which also brought Axapta). The products were sold as Dynamics AX/NAV/GP and were relaunched in the cloud under the **Dynamics 365** brand in 2016 (general company history). |
| Target market | F&SCM: mid-size to large enterprises. Business Central: small and medium businesses. |
| Deployment | Cloud on Azure, plus on-premises options (details below). |

Microsoft has two ERP products under the Dynamics 365 brand. They are separate code bases:

| Product | Origin | Target |
|---|---|---|
| **Dynamics 365 Finance & Supply Chain Management (F&SCM, "F&O")** | Dynamics AX (Axapta) | Mid-size to large enterprises |
| **Dynamics 365 Business Central (BC)** | Dynamics NAV (Navision) | Small and medium businesses |

### Deployment options — Verified

- F&SCM is primarily cloud (Microsoft-managed on Azure). An **on-premises** option ("Local Business Data") runs the application servers and SQL Server database in the customer's data centre and is managed through Lifecycle Services [S21].
- Business Central is available as SaaS and on-premises. On-premises developers can even customise the base application, although Microsoft strongly recommends extensions instead [S25].

### Architecture and technology — Verified

- **F&SCM:** X++ (an object-oriented language similar to C#) on Azure SQL in the cloud, HTML5 web client, identity through Microsoft Entra ID [S22][S23].
- **Business Central:** **AL** language, developed in Visual Studio Code with the AL extension [S25].
- Both connect to the Power Platform and Dataverse (Power BI, Power Automate, Power Apps).

### Database and integration capabilities — Verified

- In F&SCM, **data entities** are the integration contract. They are exposed through **OData** (synchronous), the Data Management Framework (batch import/export), and **custom services** that expose X++ logic as REST/SOAP [S22][S23].
- Data can be exported to Azure Data Lake or to a customer's own Azure SQL database ("BYOD") for reporting.

### Business modules — Verified

- **F&SCM:** general ledger, AP/AR, budgeting, fixed assets, procurement, inventory, warehouse management, **transportation management**, manufacturing, asset management, project accounting.
- **Business Central:** finance, sales, purchasing, inventory, warehouse management, projects, service orders and manufacturing. The Essentials plan excludes service management and manufacturing [S18].

**Logistics (relevant to us):** F&SCM Transportation Management supports transportation planning, routing, **rating with carrier rate masters**, load building, inbound/outbound loads and freight billing [S24]. Microsoft describes the module as designed for companies that engage logistics service providers to transport **their own goods** – a shipper perspective rather than a carrier/LSP one [S24].

### Customization and extensibility — Verified

F&SCM customisation is done through X++ **extensions** (no overlayering of Microsoft code) deployed as packages. BC uses AL extensions published as apps, plus a marketplace of partner apps [S25]. Power Platform adds low-code apps and flows around both.

### Reporting and BI — Verified

F&SCM ships SSRS reports per module and financial reporting [S23]. Microsoft positions Dynamics 365 and the Power Platform (including **Power BI**) as one data estate; finance and operations data can be exported to Azure Data Lake, with incremental updates, for enterprise BI [S44].

### Third-party integrations and APIs — Verified

- APIs: data entities over OData, custom services (REST/SOAP) and the Data Management Framework for batch integration (F&SCM) [S22]; standard and custom APIs in Business Central.
- Middleware: Power Automate and Azure integration services through the Power Platform [S45].
- Marketplace: **Microsoft AppSource**. Business Central lets administrators discover, install and upgrade AppSource apps from inside the product [S48].

### Licensing and pricing — Verified (Microsoft US price pages, Dec 2026)

| Licence | Price (user/month, paid yearly) |
|---|---|
| Dynamics 365 Finance | USD 210 [S16] |
| Dynamics 365 Finance Premium | USD 300 [S16] |
| Dynamics 365 Supply Chain Management | USD 210 [S17] |
| Dynamics 365 Supply Chain Management Premium | USD 300 [S17] |
| Business Central Essentials | USD 80 [S18] |
| Business Central Premium | USD 110 [S18] |

- Users who need several Dynamics 365 apps buy one **base** licence (the highest priced) plus cheaper **attach** licences [S20].
- Business Central prices increased in **November 2025**, the first increase in more than five years [S19].

### Implementation complexity, learning curve and developer experience — Our evaluation

- **F&SCM complexity: High**, close to SAP and Oracle in scope. **BC complexity: Low–medium**, often a few months with a partner.
- **Learning curve: Medium.** Lower than SAP and Oracle for a developer from the Microsoft world, but F&SCM functional knowledge (finance, supply chain setup) still takes months to learn.
- **Developer experience: the closest to our own stack.** X++ is C#-like, tooling is Visual Studio / VS Code, hosting is Azure, and integration uses OData and REST. A .NET team becomes productive faster here than with SAP or Oracle.
- **Logistics fit:** good for a shipper. A company that *sells* transport (like ours) would need extra configuration or partner solutions for carrier-side processes.

---

## 4. Odoo

### Company background and target market

| Item | Summary |
|---|---|
| Company background | Founded in 2005 in Belgium by Fabien Pinckaers as TinyERP, later OpenERP, renamed Odoo in 2014. The most widely adopted open-source ERP. |
| Target market | Small and medium businesses, increasingly larger companies through partners. |
| Editions | **Community** (open source, free) and **Enterprise** (paid, adds advanced apps, Studio, mobile apps, hosting and support). |
| Current version | **Odoo 20**, released September 2026 [S27]. |

### Deployment options — Verified

- **Odoo Online** (SaaS, standard modules only), **Odoo.sh** (managed platform-as-a-service that allows custom code) and **on-premise** (self-hosted) [S26].
- Odoo.sh and on-premise hosting of Enterprise require the **Custom** plan [S26].

### Architecture and technology — Verified (plus general knowledge of the stack)

- Python back end with its own ORM, **PostgreSQL** database, and the OWL JavaScript framework for the web client. Everything is packaged as installable **modules ("apps")** on one shared database.
- Odoo 20 adds AI agents that can create and update records, and a **Model Context Protocol (MCP)** connector to the database; AI features consume prepaid IAP credits [S27].

### Database and integration capabilities — Verified

- Since Odoo 19 the recommended external API is **JSON-2** (`POST /json/2/<model>/<method>`, authenticated with API keys) [S28].
- The older XML-RPC/JSON-RPC endpoints are **deprecated** and scheduled for removal in Odoo 22 (2028) [S29].
- External API access is **only available on the Custom plan**, not on One App Free or Standard [S28].

### Business modules — Verified

Sales, CRM, Invoicing/Accounting, Purchase, Inventory, Manufacturing (MRP), Project, Timesheets, HR (Employees, Attendance, Payroll, Fleet), Helpdesk, Field Service, eCommerce, Website, Point of Sale, Documents, Knowledge and more – all sharing the same database [S27].

**Logistics (relevant to us):** Inventory supports multi-warehouse operations, delivery orders and **shipping connectors** to carriers such as FedEx, DHL Express, UPS, USPS, Sendcloud and EasyPost for rates, labels and tracking [S30]. There is **no native transportation management system** (no carrier tendering or freight planning engine). A logistics service provider would need custom modules or third-party apps.

### Customization and extensibility — Verified

- **Odoo Studio** (no-code): custom fields, views, automations, reports. Included in the Custom plan [S26].
- **Python modules**: inherit and extend any model, view or business rule. Requires Odoo.sh or on-premise [S26].

### Reporting and BI — Verified

Pivot and graph views on every model, dashboards, and a built-in spreadsheet tool connected to live Odoo data [S27]. There is no separate data-warehouse product. Larger companies typically connect an external BI tool to PostgreSQL.

### Third-party integrations and APIs — Verified

- APIs: JSON-2 API since Odoo 19; legacy XML-RPC/JSON-RPC deprecated [S28][S29]. External API access requires the Custom plan [S28].
- Built-in connectors: shipping carriers (FedEx, DHL Express, UPS, USPS, Sendcloud, EasyPost and others) [S30].
- Marketplace: the **Odoo Apps Store** (apps.odoo.com) lists more than 80,000 free and paid modules across all Odoo versions, for example e-commerce connectors (Shopify, Magento) and payment providers [S49].

### Licensing and pricing — Verified (odoo.com/pricing, read 1 Dec 2026, US rates)

| Plan | Price per user/month | Includes |
|---|---|---|
| One App Free | USD 0 | One app, unlimited users, Odoo Online |
| Standard | USD 24.90 promotional (first 12 months, initial users) → USD 31.10 | All apps, Odoo Online only, no Studio, no external API, no multi-company |
| Custom | USD 37.40 promotional → USD 46.70 | All apps, Studio, multi-company, external API, Odoo Online / Odoo.sh / on-premise |

Source: [S26]. Odoo uses country-specific price lists, so local prices (for example in Egypt) differ. Community edition has no licence fee.

### Implementation complexity, learning curve and developer experience — Our evaluation

- **Implementation complexity: Low–medium.** Small companies can start in weeks; complex multi-company or heavily customised projects take months.
- **Learning curve: Low–medium.** Users find the interface simple. Developers need to learn the Odoo ORM, inheritance model and XML views, which takes a few weeks for an experienced Python developer.
- **Developer experience: very good.** The source code is open and readable, so you can see exactly how `sale.order` becomes `stock.picking` and then `account.move`. Python plus PostgreSQL is easy to pick up.
- **Watch-outs:** each major version can break custom modules, so upgrades need a budget. Important capabilities (API, Studio, self-hosting) are only in the higher plan.

---

## 5. ERPNext

### Company background and target market

| Item | Summary |
|---|---|
| Company background | Developed by Frappe Technologies (Mumbai). First released in 2010 [S33]. Built on the Frappe Framework, a metadata-driven full-stack web framework. |
| Target market | Small and medium businesses, cost-sensitive organisations, companies with in-house developers. |
| Licence | **ERPNext: GPLv3. Frappe Framework: MIT** [S32]. No licence or per-user fee. |
| Current version | **v16** (for example v16.26.2, July 2026) [S34]. |

### Deployment options — Verified

- **Self-hosted** on your own server at no licence cost, or hosted on **Frappe Cloud** [S31].
- Frappe Cloud bills by compute, **not per user**: shared *Sites* plans start at USD 10/month and *Servers* at USD 20/month [S31].

### Architecture and technology — Verified

- **Python** (Frappe) back end, JavaScript front end, **MariaDB** database [S33].
- Every business object is a **DocType**, defined as metadata. The framework generates database tables, forms, list views, permissions and a REST API automatically from that metadata.

### Database and integration capabilities — Verified / general knowledge

- Every DocType is exposed through an automatic **REST API** and supports webhooks and server-side scripts.
- Integrations for payments and shipping exist as apps and through the Shipment DocType's service-provider fields [S35].

### Business modules — Verified

Accounting, Selling, Buying, Stock, Manufacturing, Projects, CRM, Assets, Quality, Support, and HR/Payroll through the separate Frappe HR app [S33].

**Logistics (relevant to us):**
- **Shipment** document: tracks real shipments created from a Delivery Note or independently, including parcels, carrier, AWB number and status [S35].
- **Delivery Trip**: records deliveries made in one vehicle with a driver, delivery stops, and estimated arrival times calculated with Google Maps [S35].

This is a useful basic dispatch capability, but not a TMS (no carrier rating, tendering or freight settlement).

### Customization and extensibility — Verified

Custom fields, custom DocTypes, client and server scripts and workflows can all be configured from the UI without code. Full custom apps can be written in Python on the Frappe Framework. Because the framework is MIT-licensed, private apps built on it do not have to be published [S32].

### Reporting and BI — General knowledge

Report builder, query reports, script reports, dashboards and number cards. Advanced analytics needs an external BI tool.

### Third-party integrations and APIs — Verified

- APIs: an automatic REST API for every DocType, plus webhooks (general knowledge of the framework).
- Marketplace: the **Frappe Cloud Marketplace** offers one-click apps such as ERPNext Shipping, E-commerce Integrations, WhatsApp and payment-gateway integrations. All apps listed there must be open source (MIT or GPL-compatible) [S50].

### Licensing and pricing — Verified

- Licence: free (GPLv3) [S32].
- Hosting: from USD 10/month on Frappe Cloud, or own infrastructure [S31].
- Support/warranty and enterprise SLAs are sold separately on request. Implementation is done by partners or in-house [S31].

### Implementation complexity, learning curve and developer experience — Our evaluation

- **Implementation complexity: Low–medium.** The data model is simpler than Odoo's, and there are no licence decisions to make.
- **Learning curve: Low.** Many changes need no code (custom fields, DocTypes, scripts). Python developers can build full apps on the Frappe Framework quickly.
- **Developer experience: excellent for small teams.** The metadata-driven approach makes new modules very fast to build.
- **Watch-outs:** smaller partner ecosystem and fewer localisations than Odoo. Large-scale performance and complex multi-entity setups need experienced engineers. GPLv3 obligations apply if ERPNext itself is modified and distributed.

---

## 6. Infor CloudSuite

### Company background and target market

| Item | Summary |
|---|---|
| Company background | Infor (founded 2002) grew through acquisitions of ERP products (Baan → LN, Intentia Movex → M3, SyteLine, SX.e and others). Owned by Koch Industries. |
| Target market | Mid-size to large companies in specific industries: distribution, industrial manufacturing, food & beverage, fashion, automotive, healthcare and others. |
| Deployment | Multi-tenant SaaS on AWS (several products still exist on-premises). |
| Positioning | Industry-specific "CloudSuites" rather than one generic ERP. |

### Deployment options — Verified

- CloudSuites are delivered as **multi-tenant cloud on AWS** [S37][S41].
- Available in more than 72 countries with multi-language, multi-currency and multi-site support [S36].
- Some underlying ERP products (for example SyteLine) are also still sold on-premises (general knowledge).

### Architecture and technology — Verified

- Each CloudSuite combines an ERP engine (for example **M3** for CloudSuite Distribution Enterprise, **SX.e** for CloudSuite Distribution, **LN**, **SyteLine**) with the **Infor OS** platform [S39].
- Infor OS (marketed today as the Infor Industry Cloud Platform) provides **ION** integration and workflow, **Data Fabric**, an API gateway, document management, process intelligence and AI services, and runs **exclusively on AWS** [S37][S38].

### Database and integration capabilities — Verified

- **Infor ION** is the integration backbone (business-object documents, workflows, alerts) and provides API-level data access together with Data Fabric [S38].
- An **API Gateway** is part of the CloudSuite core [S39].

### Business modules — Verified (example: CloudSuite Distribution Enterprise)

M3 core (finance, sales, purchasing, inventory), Factory Track, Distribution Proof of Delivery, Sales Hub, and add-ons such as Demand Forecasting, **Warehouse Management System (WMS)**, CPQ, Enterprise Performance Management and **Birst** analytics [S39].

**Logistics (relevant to us):** Infor sells separate **Warehouse Management (WMS)**, **Transportation Management System (TMS)** and Logistics Management products that integrate with CloudSuites [S40].

### Customization and extensibility — General knowledge / Verified

Low-code extensions through the Mongoose framework and Infor OS (ION workflows, widgets, API gateway) [S38][S40]. Direct code changes to the multi-tenant core are not possible.

### Reporting and BI — Verified

**Birst** is Infor's cloud BI and analytics platform, offered with CloudSuites. Infor OS adds Data Fabric and analytics services [S38][S39].

### Third-party integrations and APIs — Verified

- APIs: the **ION API** gateway gives external applications a common URL, common authentication and usage logging for Infor and third-party APIs [S51]. External applications can also integrate through ION, Infor Ming.le and web services [S52].
- Integration patterns: ION supports asynchronous publish/subscribe, synchronous API calls, ETL/data ingestion, and SFTP connection points [S53].
- Marketplace: the **Infor Marketplace** lists partner apps and extensions for M3, LN, SyteLine and Infor OS (for example an ION API Gateway SDK and Salesforce integration) [S54].

### Licensing and pricing — Verified

Subscription licensed in contracted **units** under an agreed term (as listed on AWS Marketplace) [S41]. **No public list prices.**

### Implementation complexity, learning curve and developer experience — Our evaluation

- **Implementation complexity: Medium–high.** Industry pre-configuration shortens projects in the target verticals. Outside those verticals the fit is weaker.
- **Learning curve: Medium–steep.** Each CloudSuite uses a different ERP engine (M3, LN, SyteLine, SX.e), and Infor OS/ION is a separate skill set.
- **Developer experience: limited public material.** There is less community content and a smaller developer ecosystem than for SAP, Microsoft or the open-source products.
- **Logistics fit:** strong for distributors that need WMS and TMS in one vendor ecosystem.

---

## 7. Final research recommendation

All answers in this section are **our evaluation**, based on the verified facts above. Comparison tables are in `ERP_Products_Comparison_Matrix.md`; detailed pros and cons are in `ERP_Pros_and_Cons.md`.

### 7.1 Which ERP is most suitable for a small company?

**Odoo**, with **ERPNext** as the low-budget alternative.

- Odoo covers almost every department with one consistent UI, can start for free with one app, and the Standard plan is around USD 31 per user per month [S26]. Implementation can take weeks instead of months.
- ERPNext is the better choice when the company has in-house developers and wants **no per-user cost at all**: hosting starts at USD 10/month and the licence is free [S31][S32].
- Business Central is a good option for small companies that already live in Microsoft 365, but it costs more per user (USD 80–110) [S18].

### 7.2 Which ERP is most suitable for a large enterprise?

**SAP S/4HANA**, with **Oracle Fusion Cloud ERP** as the main alternative.

- SAP has the broadest functional coverage across industries and countries, flexible deployment (public, private, on-premise), and a maintenance commitment to 2040 [S3][S4].
- Oracle is the strongest alternative for finance-led organisations that want a pure SaaS model with quarterly updates [S11].
- Dynamics 365 F&SCM is the right choice for enterprises standardised on Microsoft and Azure.

### 7.3 Which ERP is most suitable for a shipment and logistics company?

**It depends on size:**

| Company profile | Recommendation | Reason |
|---|---|---|
| Large logistics service provider (3PL/freight forwarder) | **SAP S/4HANA with embedded Transportation Management** | Freight orders, carrier selection, tendering and freight settlement are standard [S7]. Forwarding orders and forwarding settlement support companies that *sell* transport [S42]. |
| Large company with a complex multi-modal network | **Oracle Fusion Cloud with OTM** | OTM explicitly serves shippers and LSPs and is strong in network planning and carrier performance by lane [S14]. |
| Small or medium logistics company (like our fictional company) | **Odoo** (or ERPNext) **plus custom shipment modules** | Affordable core (sales, inventory, purchase, accounting, HR) with open code. The missing TMS layer is built as custom modules – exactly what our prototype does. |

An important finding: most ERP "transportation" modules are designed for **shippers** – companies moving their own goods. Microsoft says this explicitly for Dynamics 365 [S24]. A company whose *product* is transport needs carrier-side features (selling transport, assigning own drivers, buying capacity from subcontracted carriers, per-shipment profitability). SAP TM and Oracle OTM support this model as standard. In the SME products it has to be built.

### 7.4 Which product offers the best customization experience?

**Odoo**, closely followed by **ERPNext**.

- Odoo combines no-code (Studio) with full-code Python modules that can inherit and change any model, view or rule, and the source is open to read [S26].
- ERPNext offers similar freedom (custom DocTypes, scripts, apps) with **no licence restrictions on any customisation feature** [S31][S32]. It is the better choice when budget matters more than ecosystem size.
- The large-enterprise products are highly extensible too, but through vendor-specific platforms (ABAP Cloud/BTP, Visual Builder, X++) and with "clean core" restrictions [S6][S13].

### 7.5 Which product provides the strongest BI and reporting capabilities?

**SAP S/4HANA** for real-time operational analytics, and **Microsoft Dynamics 365** for the most accessible company-wide BI.

- SAP's embedded analytics run on CDS views directly on in-memory HANA, so operational dashboards read live transactions without a separate warehouse [S43]. SAP Analytics Cloud adds planning and enterprise reporting [S6].
- Dynamics 365 works with the Power Platform and **Power BI** as one data estate, and finance and operations data can be exported incrementally to Azure Data Lake for enterprise BI [S44].
- Oracle (OTBI, Analytics Publisher) is equally strong for finance analytics [S13][S45].

### 7.6 Which product would we choose as the reference for our prototype, and why?

**Odoo is our primary reference, and SAP S/4HANA Transportation Management is our reference for logistics-specific concepts.**

**Why Odoo:**

1. **Its architecture is the closest to what we are building.** Odoo is a modular monolith: independent "apps" on one shared database, connected through shared master data and document links. That is exactly our design (modules as folders with their own schemas inside one solution).
2. **The source code is open.** We can study real ERP solutions to the problems the task asks about, for example how a sales order generates a delivery and then an invoice, how a chatter/activity log records changes, and how multi-company is modelled. With SAP or Oracle we could only read documentation.
3. **The document flow matches our workflow.** In Odoo: quotation → sales order → delivery order → invoice, with purchase orders and vendor bills on the other side. This maps directly onto our end-to-end scenario.
4. **Its size matches the fictional company.** A small/medium shipment company is Odoo's target market, so the reference stays realistic.

**Why borrow from SAP TM for the shipment domain:**

Odoo has no transportation management layer. SAP TM provides a well-documented vocabulary for it – freight orders, carrier selection, tendering, freight settlement [S7] – which we use to name and structure the Operations and Procurement parts of the prototype (shipment lifecycle, carrier assignment, purchase orders to carriers, vendor cost per shipment).

**What we deliberately do differently from Odoo:**

| Area | Odoo | ShipmentERP | Reason |
|---|---|---|---|
| Stack | Python, PostgreSQL | .NET 8, SQL Server, Angular | Task requirement |
| Cross-module reactions | Mostly direct method calls in the same transaction | **Domain events through a transactional outbox** | Demonstrates loose coupling and shows how modules could later be split out |
| Approvals | Per-app approval features | **One generic, policy-driven approval engine** shared by all modules | Task requires approvals to be configurable by role or department |
| Data ownership | One schema | **One SQL schema per module** | Makes module boundaries visible in the database |

---

## Sources

All links were accessed on 1 December 2026.

**SAP**
- [S1] TechTarget – Understand your S/4HANA deployment options: https://www.techtarget.com/enterprise-software/tip/Understand-your-S-4HANA-deployment-options
- [S2] SAP Learning – Technical layers and deployment variants of SAP S/4HANA: https://learning.sap.com/courses/exploring-sap-cloud-erp/describing-the-technical-layers-and-deployment-variants-of-sap-s-4hana_b81ddd87-646f-4c28-89e0-e29815cb59d5
- [S3] SAP News – New SAP S/4HANA release and maintenance strategy: https://news.sap.com/2022/09/new-sap-s4hana-release-maintenance-strategy/
- [S4] SAP Support – SAP support strategy (maintenance commitment until 2040): https://support.sap.com/onesupport
- [S5] SAP Community – ABAP Cloud FAQ: https://pages.community.sap.com/topics/abap/abap-cloud-faq
- [S6] SAP – Clean core extensibility for SAP S/4HANA Cloud (white paper): https://www.sap.com/uk/documents/2024/09/20aece06-d87e-0010-bca6-c68f7e60039b.html
- [S7] SAP Learning – Planning transportation (embedded TM): https://learning.sap.com/learning-journeys/applying-supply-chain-execution-in-sap-s-4hana-cloud-private-edition/planning-transportation
- [S8] SAP Learning – Understanding subscription licensing: https://learning.sap.com/courses/exploring-sap-cloud-erp/understanding-subscription-licensing_b664e32d-b9fb-487f-8f64-5f19894d3d9f
- [S9] The Register – SAP's "simplified" licensing (Sept 2025): https://www.theregister.com/2025/09/25/sap_licensing_mess/
- [S42] SAP Knowledge Base 2197051 – TM components incl. forwarding order and forwarding settlement: https://userapps.support.sap.com/sap/support/knowledge/en/2197051
- [S43] SAP Blogs – SAP Transportation Management embedded in S/4HANA 1709 (CDS-based embedded analytics): https://blogs.sap.com/2017/10/12/sap-transportation-management-with-s4hana-1709
- [S46] SAP Store – SAP and partner solutions marketplace: https://www.sap.com/italy/store.html

**Oracle**
- [S10] Oracle Fusion Cloud global price list: https://www.oracle.com/latam/a/ocom/docs/corporate/pricing/oracle-fusion-cloud-global-price-list.pdf
- [S11] ERP Research – Oracle ERP Cloud overview and pricing: https://erpresearch.com/pages/en-gb/oracle-erp-overview, https://erpresearch.com/en-us/oracle-erp-fusion-cloud-pricing and https://www.erpresearch.com/pricing/oracle-erp-cloud
- [S12] Oracle Docs – Fusion Cloud SCM REST services: https://docs.oracle.com/en/cloud/saas/supply-chain-and-manufacturing/25c/faips/scm-rest-services.html
- [S13] Oracle A-Team – Best practices for configuring and extending Fusion Applications: https://www.ateam-oracle.com/best-practices-for-configuring-and-extending-fusion-applications-cloud
- [S14] Oracle – Oracle Transportation Management Cloud data sheet: https://oracle.com/a/ocom/docs/applications/supply-chain-management/oracle-transportation-management-cloud-ds.pdf
- [S15] Oracle – Oracle Fusion Cloud Logistics: https://www.oracle.com/id/scm/logistics/
- [S47] Oracle – AI Agent Marketplace announcement and Oracle Cloud Marketplace (integrations): https://www.oracle.com/artificial-intelligence/ai-agents/oracle-announces-ai-agent-marketplace/ and https://cloudmarketplace.oracle.com/marketplace/integration
- [S45] Oracle Docs – Procurement terminology (Oracle Analytics Publisher, BICC, VBCS): https://docs.oracle.com/en/cloud/saas/procurement/24d/fainp/prc-terminology.html

**Microsoft**
- [S16] Dynamics 365 Finance pricing: https://dynamics.microsoft.com/en-us/finance/pricing
- [S17] Dynamics 365 Supply Chain Management pricing: https://www.microsoft.com/en-us/dynamics-365/products/supply-chain-management/pricing
- [S18] Dynamics 365 Business Central pricing: https://www.microsoft.com/dynamics-365/products/business-central/pricing
- [S19] Microsoft Dynamics 365 blog – New Business Central pricing effective November 2025: https://www.microsoft.com/en-us/dynamics-365/blog/business-leader/2025/05/06/new-microsoft-dynamics-365-business-central-pricing-effective-november-2025/
- [S20] Microsoft Licensing – Dynamics 365 (base and attach licences): https://www.microsoft.com/licensing/guidance/Dynamics-365
- [S21] Microsoft Learn – Finance + Operations on-premises deployment overview: https://learn.microsoft.com/en-us/dynamics365/fin-ops-core/dev-itpro/deployment/on-premises-overview
- [S22] Microsoft Learn – Integration concepts for finance and operations apps: https://learn.microsoft.com/en-us/training/modules/integration-concepts-finance-operations/1-introduction
- [S23] Microsoft Learn – Application components and architecture: https://learn.microsoft.com/training/modules/explore-technical-architecture-finance-operations/application-components-architecture
- [S24] Microsoft Learn – Transportation management overview and module introduction: https://docs.microsoft.com/en-us/dynamics365/unified-operations/supply-chain/transportation/transportation-management-overview and https://docs.microsoft.com/en-us/learn/modules/configure-transportation-management-dyn365-fo/1-introduction
- [S25] Microsoft Learn – Business Central on-premises AL customisation: https://learn.microsoft.com/en-us/dynamics365/business-central/dev-itpro/developer/devenv-publish-code-customization
- [S48] Microsoft Learn – Manage AppSource apps in Business Central: https://learn.microsoft.com/en-au/Dynamics365/business-central/admin-manage-appsource-apps
- [S44] Microsoft Learn – Business intelligence, reporting and analytics: data estate components: https://learn.microsoft.com/en-us/dynamics365/guidance/implementation-guide/business-intelligence-reporting-analytics-data-estate-components

**Odoo**
- [S26] Odoo pricing: https://www.odoo.com/pricing
- [S27] Odoo 20 release notes: https://www.odoo.com/odoo-20-release-notes
- [S28] Odoo documentation – External JSON-2 API (v19): https://www.odoo.com/documentation/19.0/developer/reference/external_api.html
- [S29] Apideck – How to integrate with the Odoo API (deprecation timeline): https://www.apideck.com/blog/how-to-integrate-with-the-odoo-api
- [S30] Odoo documentation – Third-party shipping carriers: https://www.odoo.com/documentation/18.0/applications/inventory_and_mrp/inventory/shipping_receiving/setup_configuration/third_party_shipper.html
- [S49] Odoo Apps Store: https://apps.odoo.com/apps/modules/browse

**ERPNext / Frappe**
- [S31] Frappe – ERPNext pricing: https://frappe.io/pricing
- [S32] Frappe Docs – License and trademark: https://docs.frappe.io/legal/others/license-and-trademark
- [S33] Wikipedia – ERPNext: https://en.wikipedia.org/wiki/ERPNext
- [S34] ERPNext repository summary (latest v16 release): https://dev.co/erp/open-source/erpnext and https://github.com/frappe/erpnext
- [S35] ERPNext documentation – Shipment and Delivery Trip: https://docs.frappe.io/erpnext/shipment and https://docs.frappe.io/erpnext/delivery-trip
- [S50] Frappe Cloud Marketplace and marketplace documentation: https://cloud.frappe.io/marketplace and https://docs.frappe.io/cloud/marketplace

**Infor**
- [S36] Infor – Cloud strategy: https://infor.com/products/cloud-strategy
- [S37] Infor – Industry Cloud Platform (technology): https://www.infor.com/en-ca/technology
- [S38] AWS Partner Network blog – Infor OS on AWS: https://aws.amazon.com/blogs/apn/infor-os-on-aws-accelerates-intelligent-business-solutions-with-ai-and-data-capabilities
- [S39] Infor Docs – CloudSuite Distribution Enterprise solution overview: https://docs.infor.com/m3csdise/latest/en-us/csdiselib/solution_overview_distribution-enterprise/nyj1693564666315.html
- [S40] Infor – Product list (WMS, TMS, Logistics Management, SyteLine, M3, LN): https://www.infor.com/products
- [S41] AWS Marketplace – Infor CloudSuite listing (unit-based contract): https://aws.amazon.com/marketplace/pp/prodview-4rgukn4tgxngi
- [S51] Infor Docs – ION API overview: https://docs.infor.com/ionapi/2021-x/en-us/ionapiag_cloud/ufb1489186824252.html
- [S52] Infor Docs – Integrations of external applications (ION, Ming.le, web services): https://docs.infor.com/csad/2022.x/en-us/csadpov/wvh1452008249107.html
- [S53] AWS Partner Network blog – Integrating Infor CloudSuite with AWS (integration patterns): https://aws.amazon.com/blogs/apn/strategies-patterns-and-security-measures-for-integrating-infor-cloudsuite-with-aws
- [S54] Infor Marketplace: https://marketplace.infor.com
