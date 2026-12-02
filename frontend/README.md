# ShipmentERP – Angular frontend

Angular 17 (standalone components, signals, lazy routes) + Chart.js.

```bash
npm install
npm start            # http://localhost:4200, proxies /api to https://localhost:7204 (proxy.conf.json)
npm run build        # production build in dist/shipment-erp/browser
```

Start the API first (`dotnet run --project src/ShipmentERP.API`). Sign in with any seeded demo user (password `Passw0rd!`);
the navigation shows only the screens the user's permissions allow – the API enforces the same permissions.

Structure: `core/` (API endpoints, permissions, routes, models, auth, interceptors), `shared/` (data table, KPI card, chart,
filter bar), `layout/` (shell and navigation), `features/` (one folder per department).
