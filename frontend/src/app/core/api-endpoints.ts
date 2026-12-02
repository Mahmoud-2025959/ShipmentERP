import { environment } from '../../environments/environment';

const root = `${environment.apiUrl}/api`;

/** Every API route the frontend calls, defined once (mirrors ApiRoutes on the server). */
export const ApiEndpoints = {
  login: `${root}/auth/login`,
  customers: `${root}/customers`,
  shipmentRequests: `${root}/shipment-requests`,
  quotations: `${root}/quotations`,
  salesOrders: `${root}/sales-orders`,
  shipments: `${root}/shipments`,
  drivers: `${root}/drivers`,
  employees: `${root}/employees`,
  departments: `${root}/departments`,
  jobPositions: `${root}/job-positions`,
  attendance: `${root}/attendance`,
  warehouses: `${root}/warehouses`,
  inventoryItems: `${root}/inventory-items`,
  inventoryMovements: `${root}/inventory-movements`,
  purchaseRequests: `${root}/purchase-requests`,
  purchaseOrders: `${root}/purchase-orders`,
  vendors: `${root}/vendors`,
  vendorContracts: `${root}/vendor-contracts`,
  vendorEvaluations: `${root}/vendor-evaluations`,
  customerInvoices: `${root}/customer-invoices`,
  vendorInvoices: `${root}/vendor-invoices`,
  payments: `${root}/payments`,
  expenses: `${root}/expenses`,
  approvals: `${root}/approvals`,
  approvalPolicies: `${root}/approval-policies`,
  auditLogs: `${root}/audit-logs`,
  notifications: `${root}/notifications`,
  dashboards: `${root}/dashboards`
} as const;

/** Action segments appended to a resource: `${ApiEndpoints.shipments}/${id}/${ApiActions.assign}`. */
export const ApiActions = {
  submit: 'submit',
  approve: 'approve',
  reject: 'reject',
  pending: 'pending',
  assign: 'assign',
  dispatch: 'dispatch',
  status: 'status',
  delay: 'delay',
  deliver: 'deliver',
  cancel: 'cancel',
  requireExternalCarrier: 'require-external-carrier',
  requestQuotes: 'request-quotes',
  quotations: 'quotations',
  select: 'select',
  payments: 'payments',
  profitability: 'profitability',
  availability: 'availability',
  receipts: 'receipts',
  dispatches: 'dispatches',
  losses: 'losses',
  performance: 'performance',
  overview: 'overview',
  checkIn: 'check-in',
  checkOut: 'check-out',
  export: 'export',
  shipments: 'shipments'
} as const;

export const DashboardKinds = {
  executive: 'executive',
  operations: 'operations',
  finance: 'finance',
  vendors: 'vendors'
} as const;
export type DashboardKind = (typeof DashboardKinds)[keyof typeof DashboardKinds];

export const ReportFormats = { excel: 'Excel', pdf: 'Pdf' } as const;
export type ReportFormat = (typeof ReportFormats)[keyof typeof ReportFormats];
