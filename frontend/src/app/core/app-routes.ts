/** Route paths of the SPA, defined once and used by the router config, the navigation and links. */
export const AppRoutes = {
  login: 'login',
  dashboards: 'dashboards',
  executive: 'executive',
  operations: 'operations',
  finance: 'finance',
  vendors: 'vendors',
  drillDown: 'shipments',
  sales: 'sales',
  customers: 'customers',
  quotations: 'quotations',
  salesOrders: 'sales-orders',
  shipments: 'shipments',
  warehouse: 'warehouse',
  procurement: 'procurement',
  purchaseRequests: 'purchase-requests',
  purchaseOrders: 'purchase-orders',
  financeModule: 'finance',
  customerInvoices: 'customer-invoices',
  vendorInvoices: 'vendor-invoices',
  hr: 'hr',
  employees: 'employees',
  attendance: 'attendance',
  vendorManagement: 'vendor-management',
  contracts: 'contracts',
  admin: 'admin',
  approvals: 'approvals',
  policies: 'approval-policies',
  audit: 'audit',
  idParam: ':id'
} as const;

/** Absolute links, e.g. link(AppRoutes.shipments, id) → "/shipments/<id>". */
export function link(...segments: string[]): string {
  return '/' + segments.join('/');
}
