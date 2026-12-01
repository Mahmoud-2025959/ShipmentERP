# ERP Products – Pros and Cons

> Part 2 of Task 9. Research date: **1 December 2026**.
> This document is mostly **our evaluation**. Each evaluation is anchored in verified facts from `ERP_Products_Research.md` – the source ids in brackets (for example `[S7]`) point to that document's source list.

## Coverage of the required points

For **every** product the task asks for seven points. Each product section below has one heading per point:

| Required point (task text) | Heading in each product section |
|---|---|
| Main advantages | Main advantages |
| Main disadvantages | Main disadvantages |
| Best use cases | Best use cases |
| Limitations | Limitations |
| Typical customer profile | Typical customer profile |
| Reasons a company might choose it | Reasons a company might choose it |
| Reasons a company might avoid it | Reasons a company might avoid it |

## Summary

| Product | One-line verdict |
|---|---|
| SAP S/4HANA | The most complete ERP, including transport management, but expensive and complex – built for large enterprises. |
| Oracle Fusion Cloud ERP | Excellent finance and procurement as pure SaaS, with strong logistics through OTM – for finance-led large companies. |
| Microsoft Dynamics 365 | Two products in one brand: F&SCM for enterprises, Business Central for SMBs. The best fit for Microsoft/.NET shops and Power BI users. |
| Odoo | The best value for SMBs: every department in one open-source platform. Not a transport system out of the box. |
| ERPNext | No licence cost and a very productive framework, but a smaller ecosystem and basic analytics. |
| Infor CloudSuite | Deep, industry-specific cloud suites on AWS – strong for distributors and manufacturers in its target industries. |

---

## 1. SAP S/4HANA

### Main advantages
- **Broadest functional coverage** of any product researched: finance, controlling, supply chain, manufacturing, asset management, and **embedded Transportation Management** with freight orders, carrier selection, tendering and freight settlement [S7].
- **Supports logistics service providers**, not only shippers (forwarding orders and forwarding settlement components) [S42].
- **Flexible deployment**: public cloud, private cloud, or on-premise [S1][S2], with a maintenance commitment to 2040 [S3][S4].
- **Real-time analytics** on in-memory HANA through CDS views [S43].
- A clear, modern extension strategy (clean core, ABAP Cloud, BTP) that keeps upgrades safe [S5][S6].

### Main disadvantages
- **Cost**: no public prices, enterprise-level contracts, plus expensive partner-led implementation [S9].
- **Complexity**: large scope, steep learning curve, specialised skills (ABAP, Fiori, BTP).
- **Licensing is hard to understand** – the FUE metric for private cloud and per-user pricing for public cloud have been criticised by user groups [S9].
- The public edition limits customization in exchange for standardisation [S1].

### Best use cases
Multinational groups, complex manufacturing and supply chains, large logistics service providers, regulated industries that need strong controls.

### Limitations
- Runs only on SAP HANA.
- HR and full CRM are separate SAP products (SuccessFactors, Sales/Service Cloud).
- Small companies cannot use most of its depth and still pay for its complexity.

### Typical customer profile
Revenue in the hundreds of millions or more, thousands of users, operations in several countries, a dedicated internal SAP competence centre plus implementation partners.

### Reasons a company might choose it
- It needs one global template across many countries and legal entities.
- Logistics is the core business and must be managed with standard TM functionality.
- It already runs SAP ECC and must migrate before end of mainstream maintenance.

### Reasons a company might avoid it
- Limited budget or a small IT team.
- It wants fast, low-risk implementation.
- It prefers open technology or wants to own and change its source code.

---

## 2. Oracle Fusion Cloud ERP

### Main advantages
- **Very strong finance, procurement and compliance**, a core strength analysts consistently highlight [S11].
- **Pure SaaS with quarterly updates**: no infrastructure to manage and continuous new features [S11].
- **Oracle Transportation Management** serves both shippers and logistics service providers, with carrier performance by lane and shipping documents [S14].
- Good integration options: REST APIs, file-based data import, BI Cloud Connector and Oracle Integration Cloud [S12][S14].
- Embedded real-time reporting with OTBI and formatted documents with Analytics Publisher [S13][S45].

### Main disadvantages
- **No on-premise option** for Fusion [S11].
- **Mandatory quarterly updates** must be regression-tested four times a year [S11].
- **High cost** and negotiated pricing; analysts report USD 175–625 per user/month depending on module [S11].
- OTM, WMS and GTM are additional products with their own licences.

### Best use cases
Finance-led enterprises, shared-service centres, organisations with complex procurement, and companies running multi-modal transport networks with OTM.

### Limitations
- Not suited for small businesses [S11].
- Customization is limited to Oracle's extension tools; no changes to the SaaS core.

### Typical customer profile
Large and mid-to-large companies with a strong CFO/finance agenda, often moving from Oracle E-Business Suite, PeopleSoft or JD Edwards.

### Reasons a company might choose it
- It wants best-in-class financials in a cloud-only model.
- It already uses Oracle databases or applications.
- It needs a proven TMS for a complex transport network.

### Reasons a company might avoid it
- Data residency or policy requires on-premise.
- It cannot afford the testing effort of quarterly releases.
- It is a small business.

---

## 3. Microsoft Dynamics 365 (Finance & SCM / Business Central)

### Main advantages
- **Two sizes in one ecosystem**: Business Central for SMBs (USD 80–110 per user/month) and F&SCM for enterprises (USD 210 per app, Premium 300) [S16][S17][S18].
- **Transparent public pricing**, unlike SAP, Oracle and Infor [S16]–[S18].
- **Best integration with Microsoft tools**: Microsoft 365, Power BI, Power Automate, Power Apps, Azure data services [S44].
- **Familiar technology for .NET teams**: X++ is C#-like, AL is developed in VS Code, integration uses OData/REST [S22][S25].
- **Deployment choice**: cloud, F&SCM on-premises (Local Business Data) and full BC on-premises [S21][S25].
- F&SCM has a **Transportation Management** module with rating, routing and load building [S24].

### Main disadvantages
- The two products are **different code bases**: moving from BC to F&SCM is a re-implementation, not an upgrade.
- F&SCM implementation is nearly as heavy as SAP or Oracle.
- Transportation Management is designed for companies shipping **their own goods**, not for carriers and logistics providers [S24].
- Business Central prices increased in November 2025 [S19].

### Best use cases
Companies standardised on Microsoft 365 and Azure; distributors and manufacturers; SMBs that want a mainstream product with a large partner network (BC).

### Limitations
- Closed source; customization only through extensions.
- BC has only basic shipping functionality and limited HR.
- Licensing of base vs attach licences needs careful planning [S20].

### Typical customer profile
- **BC:** 10–250 users, often moving from QuickBooks, Sage or Dynamics NAV.
- **F&SCM:** hundreds to thousands of users, multi-entity, often moving from Dynamics AX.

### Reasons a company might choose it
- Strong Microsoft ecosystem and in-house .NET/Azure skills.
- Power BI is already the company's reporting standard.
- It wants predictable, published per-user pricing.

### Reasons a company might avoid it
- Its core process is selling transport (needs carrier/LSP functionality).
- It wants to own and change its ERP source code.
- It is unsure whether it will outgrow BC (the move to F&SCM is costly).

---

## 4. Odoo

### Main advantages
- **Every department on one platform and one database**: Sales, CRM, Inventory, Purchase, Accounting, HR, Fleet, Project, Helpdesk, eCommerce and more [S27].
- **Low entry cost**: One App Free, Standard at USD 24.90 promotional / 31.10 regular per user/month, Community edition free [S26].
- **Open source core** that developers can read and extend with Python modules [S26].
- **No-code customization** with Odoo Studio (Custom plan) [S26].
- Fast-moving product: Odoo 20 (September 2026) added AI agents and an MCP connector [S27].
- **Shipping connectors** for DHL, FedEx, UPS, USPS, Sendcloud and others for rates, labels and tracking [S30].

### Main disadvantages
- **No transportation management layer**: no freight planning, carrier tendering or freight settlement [S30].
- **Important features are only in the Custom plan**: external API, Studio, multi-company, Odoo.sh and on-premise hosting [S26][S28].
- **Upgrades can break customizations**, because each yearly major version changes the framework. API changes (XML-RPC deprecated, JSON-2 introduced) must be followed [S28][S29].
- BI is good for operational reporting but not a full data-warehouse solution.
- AI features in Odoo 20 consume paid IAP credits [S27].

### Best use cases
Small and medium businesses that want all departments integrated quickly; companies that expect to add custom modules; startups that grow app by app.

### Limitations
- Quality of implementation depends heavily on the partner.
- Very large transaction volumes and complex multi-country groups need careful architecture.
- Prices differ by country because Odoo uses regional price lists.

### Typical customer profile
5–300 users, one or a few countries, a mix of standard apps and some custom development.

### Reasons a company might choose it
- Best functionality-per-cost for an SME.
- It wants to start small (one app) and expand.
- It values open code and a large app ecosystem.

### Reasons a company might avoid it
- It needs standard TMS functionality out of the box.
- It is not willing to budget for upgrade work on custom modules.
- It needs the external API but does not want the Custom plan price.

---

## 5. ERPNext

### Main advantages
- **Free licence** (GPLv3) and **no per-user pricing**, even on Frappe Cloud, where hosting starts at USD 10/month [S31][S32].
- **Metadata-driven Frappe Framework**: forms, lists, permissions and a REST API are generated from DocType definitions, which makes development very fast [S33].
- The framework is **MIT-licensed**, so private apps built on it do not have to be published [S32].
- Useful basic logistics documents: **Shipment** and **Delivery Trip** with driver, vehicle, stops and Google Maps ETA [S35].
- Fully self-hostable on simple infrastructure (MariaDB, Python) [S33].

### Main disadvantages
- **Smaller ecosystem** of partners and apps than Odoo.
- **Basic BI**: reports and dashboards, but advanced analytics needs an external tool.
- No TMS functionality (no carrier rating, tendering or freight settlement).
- Fewer country localisations than Odoo; legal requirements such as national e-invoicing must be checked per country and often come from community or partner apps.

### Best use cases
Cost-sensitive SMBs, companies with their own developers, organisations that want full control over code and data.

### Limitations
- HR is a separate app (Frappe HR).
- GPLv3 obligations apply when ERPNext itself is modified and distributed [S32].
- Large-scale or multi-entity deployments need experienced engineers.

### Typical customer profile
10–200 users, manufacturing, distribution or services, often with an in-house technical team.

### Reasons a company might choose it
- Zero licence cost and predictable hosting cost.
- It wants to build its own modules quickly.
- It needs to self-host for policy or cost reasons.

### Reasons a company might avoid it
- It needs a large local partner network or many localisations.
- It needs advanced BI or enterprise-grade support SLAs out of the box.

---

## 6. Infor CloudSuite

### Main advantages
- **Industry-specific suites** (distribution, industrial, food & beverage, fashion, automotive …) with preconfigured processes [S36][S40].
- **Multi-tenant cloud on AWS** with multi-language, multi-currency and multi-site support in more than 72 countries [S36][S37].
- **Infor OS / ION** provides integration, workflows, API gateway, data fabric and AI services in one platform [S38][S39].
- **Birst** analytics and dedicated **WMS** and **TMS** products available [S39][S40].

### Main disadvantages
- **No public pricing**; contracts are negotiated in subscription units [S41].
- **Several different ERP engines** (M3, LN, SyteLine, SX.e) under one brand, so skills do not transfer between suites.
- **Smaller developer community** and less public learning material than SAP, Microsoft or the open-source products.
- Customization is limited to platform tools in the multi-tenant cloud.

### Best use cases
Mid-size to large distributors and manufacturers whose industry matches a CloudSuite, especially when WMS and TMS are needed from the same vendor.

### Limitations
- Weaker fit outside its target industries.
- A logistics service provider (rather than a distributor) is not its core target.

### Typical customer profile
Mid-market to large companies in distribution or manufacturing, often existing Infor (M3/LN/SyteLine) customers moving to the cloud.

### Reasons a company might choose it
- Its industry has a ready-made CloudSuite.
- It wants a cloud ERP on AWS with integrated WMS/TMS options.

### Reasons a company might avoid it
- Its industry is not covered by a CloudSuite.
- It needs transparent pricing or a large local talent pool.

---

## 7. What this means for our prototype

| Lesson from the products | How ShipmentERP applies it |
|---|---|
| SAP and Oracle separate the generic ERP core from transport management, and both model freight orders, carrier selection and settlement [S7][S14]. | Operations owns the shipment lifecycle; Procurement buys carrier capacity with purchase orders; Finance records vendor cost per shipment. |
| Odoo shows how one shared database and document links connect all departments [S27]. | One database, one schema per module, every document references its source document. |
| Clean-core strategies (SAP) and extension-only models (Microsoft) protect upgrades [S6][S25]. | Business rules live in the Domain layer; external providers sit behind adapters; controllers contain no workflow logic. |
| Policy-driven approvals are standard in enterprise ERPs. | One generic approval engine with configurable policies by document type, amount, role and department. |
| Most SME products lack a TMS for logistics providers [S24][S30][S35]. | The prototype implements that missing layer: shipment state machine, carrier/driver assignment, tracking history, delays and delivery confirmation. |
