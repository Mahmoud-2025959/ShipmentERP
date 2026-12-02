/** Permission claims issued by the API (mirror of Permissions.cs). The API enforces them; the UI only hides what cannot be used. */
export const Permissions = {
  customersRead: 'customers.read',
  customersWrite: 'customers.write',
  salesRead: 'sales.read',
  salesWrite: 'sales.write',
  approvalsRead: 'approvals.read',
  approvalsDecide: 'approvals.decide',
  approvalPoliciesManage: 'approvals.policies.manage',
  shipmentsRead: 'shipments.read',
  shipmentsWrite: 'shipments.write',
  warehouseRead: 'warehouse.read',
  warehouseWrite: 'warehouse.write',
  procurementRead: 'procurement.read',
  procurementWrite: 'procurement.write',
  vendorsRead: 'vendors.read',
  vendorsWrite: 'vendors.write',
  vendorsApprove: 'vendors.approve',
  financeRead: 'finance.read',
  financeWrite: 'finance.write',
  hrRead: 'hr.read',
  hrWrite: 'hr.write',
  dashboardExecutive: 'dashboard.executive',
  reportsRead: 'reports.read',
  auditRead: 'audit.read',
  adminUsers: 'admin.users'
} as const;
export type Permission = (typeof Permissions)[keyof typeof Permissions];
