import { Routes } from '@angular/router';
import { AppRoutes } from './core/app-routes';
import { RequiredPermissions, permissionGuard } from './core/auth/permission.guard';
import { Permission, Permissions } from './core/permissions';
import { homeRedirect } from './layout/home-redirect';
import { ShellComponent } from './layout/shell.component';

const needs = (...permissions: Permission[]) => ({ canActivate: [permissionGuard], data: { [RequiredPermissions]: permissions } });

/** Feature screens are lazy-loaded; every route declares the permission it needs (the API checks it again). */
export const routes: Routes = [
  { path: AppRoutes.login, loadComponent: () => import('./features/login/login.component').then(m => m.LoginComponent) },
  {
    path: '',
    component: ShellComponent,
    canActivate: [permissionGuard],
    children: [
      { path: '', pathMatch: 'full', canActivate: [homeRedirect], children: [] },
      { path: `${AppRoutes.dashboards}/${AppRoutes.executive}`, ...needs(Permissions.dashboardExecutive),
        loadComponent: () => import('./features/dashboards/executive-dashboard.component').then(m => m.ExecutiveDashboardComponent) },
      { path: `${AppRoutes.dashboards}/${AppRoutes.operations}`, ...needs(Permissions.reportsRead),
        loadComponent: () => import('./features/dashboards/operations-dashboard.component').then(m => m.OperationsDashboardComponent) },
      { path: `${AppRoutes.dashboards}/${AppRoutes.finance}`, ...needs(Permissions.financeRead),
        loadComponent: () => import('./features/dashboards/finance-dashboard.component').then(m => m.FinanceDashboardComponent) },
      { path: `${AppRoutes.dashboards}/${AppRoutes.vendors}`, ...needs(Permissions.reportsRead),
        loadComponent: () => import('./features/dashboards/vendor-dashboard.component').then(m => m.VendorDashboardComponent) },
      { path: `${AppRoutes.dashboards}/${AppRoutes.drillDown}`, ...needs(Permissions.reportsRead),
        loadComponent: () => import('./features/dashboards/drill-down.component').then(m => m.DrillDownComponent) },

      { path: `${AppRoutes.sales}/${AppRoutes.customers}`, ...needs(Permissions.customersRead),
        loadComponent: () => import('./features/sales/customers.component').then(m => m.CustomersComponent) },
      { path: `${AppRoutes.sales}/${AppRoutes.quotations}`, ...needs(Permissions.salesRead),
        loadComponent: () => import('./features/sales/quotations.component').then(m => m.QuotationsComponent) },
      { path: `${AppRoutes.sales}/${AppRoutes.quotations}/${AppRoutes.idParam}`, ...needs(Permissions.salesRead),
        loadComponent: () => import('./features/sales/quotation-detail.component').then(m => m.QuotationDetailComponent) },
      { path: `${AppRoutes.sales}/${AppRoutes.salesOrders}`, ...needs(Permissions.salesRead),
        loadComponent: () => import('./features/sales/sales-orders.component').then(m => m.SalesOrdersComponent) },

      { path: AppRoutes.shipments, ...needs(Permissions.shipmentsRead),
        loadComponent: () => import('./features/operations/shipments.component').then(m => m.ShipmentsComponent) },
      { path: `${AppRoutes.shipments}/${AppRoutes.idParam}`, ...needs(Permissions.shipmentsRead),
        loadComponent: () => import('./features/operations/shipment-detail.component').then(m => m.ShipmentDetailComponent) },
      { path: AppRoutes.warehouse, ...needs(Permissions.warehouseRead),
        loadComponent: () => import('./features/warehouse/warehouses.component').then(m => m.WarehousesComponent) },

      { path: `${AppRoutes.procurement}/${AppRoutes.purchaseRequests}`, ...needs(Permissions.procurementRead),
        loadComponent: () => import('./features/procurement/purchase-requests.component').then(m => m.PurchaseRequestsComponent) },
      { path: `${AppRoutes.procurement}/${AppRoutes.purchaseOrders}`, ...needs(Permissions.procurementRead),
        loadComponent: () => import('./features/procurement/purchase-orders.component').then(m => m.PurchaseOrdersComponent) },
      { path: AppRoutes.vendorManagement, ...needs(Permissions.vendorsRead),
        loadComponent: () => import('./features/vendors/vendors.component').then(m => m.VendorsComponent) },

      { path: `${AppRoutes.financeModule}/${AppRoutes.customerInvoices}`, ...needs(Permissions.financeRead),
        loadComponent: () => import('./features/finance/customer-invoices.component').then(m => m.CustomerInvoicesComponent) },
      { path: `${AppRoutes.financeModule}/${AppRoutes.vendorInvoices}`, ...needs(Permissions.financeRead),
        loadComponent: () => import('./features/finance/vendor-invoices.component').then(m => m.VendorInvoicesComponent) },

      { path: `${AppRoutes.hr}/${AppRoutes.employees}`, ...needs(Permissions.hrRead),
        loadComponent: () => import('./features/hr/employees.component').then(m => m.EmployeesComponent) },
      { path: `${AppRoutes.hr}/${AppRoutes.attendance}`, ...needs(Permissions.hrRead),
        loadComponent: () => import('./features/hr/attendance.component').then(m => m.AttendanceComponent) },

      { path: `${AppRoutes.admin}/${AppRoutes.approvals}`, ...needs(Permissions.approvalsRead),
        loadComponent: () => import('./features/admin/approvals.component').then(m => m.ApprovalsComponent) },
      { path: `${AppRoutes.admin}/${AppRoutes.policies}`, ...needs(Permissions.approvalsRead),
        loadComponent: () => import('./features/admin/approval-policies.component').then(m => m.ApprovalPoliciesComponent) },
      { path: `${AppRoutes.admin}/${AppRoutes.audit}`, ...needs(Permissions.auditRead),
        loadComponent: () => import('./features/admin/audit.component').then(m => m.AuditComponent) }
    ]
  },
  { path: '**', redirectTo: '' }
];
