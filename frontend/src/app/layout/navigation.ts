import { AppRoutes, link } from '../core/app-routes';
import { Permission, Permissions } from '../core/permissions';

export interface NavItem { label: string; url: string; permission: Permission; }
export interface NavGroup { title: string; items: NavItem[]; }

/** The sidebar, grouped by department. Items the user has no permission for are hidden (the API still enforces it). */
export const Navigation: NavGroup[] = [
  { title: 'Management', items: [
    { label: 'Executive dashboard', url: link(AppRoutes.dashboards, AppRoutes.executive), permission: Permissions.dashboardExecutive },
    { label: 'Operations dashboard', url: link(AppRoutes.dashboards, AppRoutes.operations), permission: Permissions.reportsRead },
    { label: 'Finance dashboard', url: link(AppRoutes.dashboards, AppRoutes.finance), permission: Permissions.financeRead },
    { label: 'Vendor dashboard', url: link(AppRoutes.dashboards, AppRoutes.vendors), permission: Permissions.reportsRead }
  ] },
  { title: 'Sales & CRM', items: [
    { label: 'Customers', url: link(AppRoutes.sales, AppRoutes.customers), permission: Permissions.customersRead },
    { label: 'Quotations', url: link(AppRoutes.sales, AppRoutes.quotations), permission: Permissions.salesRead },
    { label: 'Sales orders', url: link(AppRoutes.sales, AppRoutes.salesOrders), permission: Permissions.salesRead }
  ] },
  { title: 'Operations', items: [
    { label: 'Shipments', url: link(AppRoutes.shipments), permission: Permissions.shipmentsRead },
    { label: 'Warehouses', url: link(AppRoutes.warehouse), permission: Permissions.warehouseRead }
  ] },
  { title: 'Procurement', items: [
    { label: 'Purchase requests', url: link(AppRoutes.procurement, AppRoutes.purchaseRequests), permission: Permissions.procurementRead },
    { label: 'Purchase orders', url: link(AppRoutes.procurement, AppRoutes.purchaseOrders), permission: Permissions.procurementRead },
    { label: 'Vendors', url: link(AppRoutes.vendorManagement), permission: Permissions.vendorsRead }
  ] },
  { title: 'Finance', items: [
    { label: 'Customer invoices', url: link(AppRoutes.financeModule, AppRoutes.customerInvoices), permission: Permissions.financeRead },
    { label: 'Vendor invoices', url: link(AppRoutes.financeModule, AppRoutes.vendorInvoices), permission: Permissions.financeRead }
  ] },
  { title: 'Human resources', items: [
    { label: 'Employees', url: link(AppRoutes.hr, AppRoutes.employees), permission: Permissions.hrRead },
    { label: 'Attendance', url: link(AppRoutes.hr, AppRoutes.attendance), permission: Permissions.hrRead }
  ] },
  { title: 'Administration', items: [
    { label: 'Approvals', url: link(AppRoutes.admin, AppRoutes.approvals), permission: Permissions.approvalsRead },
    { label: 'Approval policies', url: link(AppRoutes.admin, AppRoutes.policies), permission: Permissions.approvalsRead },
    { label: 'Audit log', url: link(AppRoutes.admin, AppRoutes.audit), permission: Permissions.auditRead }
  ] }
];
