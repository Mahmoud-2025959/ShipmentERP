import { ApprovableDocumentType, ShipmentStatus } from './enums';
import { Warehouse } from './models';

/** Shared dashboard filter (query string of every dashboard, drill-down and export). */
export interface DashboardFilter {
  from?: string; to?: string; departmentId?: string; customerId?: string; vendorId?: string; status?: ShipmentStatus | ''; destination?: string;
}

export interface ProfitAndLoss {
  revenue: number; carrierCosts: number; accruedCarrierCosts: number; otherExpenses: number; totalCosts: number;
  profit: number; margin?: number; isEstimate: boolean;
}
export interface DeliveryPerformance { delivered: number; onTime: number; late: number; onTimeRate: number; averageDeliveryDays: number; }

export interface ExecutiveDashboard {
  generatedAtUtc: string; currency: string;
  shipments: { total: number; inProgress: number; delivered: number; delayed: number; cancelled: number };
  profitAndLoss: ProfitAndLoss;
  receivables: { outstanding: number; overdue: number; openInvoices: number };
  outstandingPayables: number;
  approvals: { pending: number; approvedInPeriod: number; rejectedInPeriod: number; pendingByType: { documentType: ApprovableDocumentType; count: number; amount: number }[] };
  departments: {
    sales: { quotationsIssued: number; quotationsConverted: number; conversionRate: number };
    operations: DeliveryPerformance;
    warehouseUtilization: number;
    procurement: { openPurchaseRequests: number; purchaseOrdersAwaitingApproval: number; purchaseOrdersApproved: number };
    workforce: { activeEmployees: number; employeesOnLeave: number; availableDrivers: number };
  };
}

export interface OperationsDashboard {
  generatedAtUtc: string;
  shipmentsByStatus: { status: ShipmentStatus; count: number }[];
  delivery: DeliveryPerformance;
  delayedByCarrier: { carrierVendorId?: string; carrierName: string; delayedNow: number; lateDeliveries: number }[];
  volumeByDestination: { city: string; country: string; shipments: number; weightKg: number; volumeCbm: number }[];
  warehouses: Warehouse[];
}

export interface FinanceDashboard {
  generatedAtUtc: string; currency: string; profitAndLoss: ProfitAndLoss;
  byMonth: { year: number; month: number; revenue: number; expenses: number; profit: number }[];
  receivables: { outstanding: number; current: number; overdue1To30: number; overdue31To60: number; overdueOver60: number; openInvoices: number };
  outstandingPayables: number;
  revenueByCustomer: { customerId: string; customerName: string; invoices: number; revenue: number }[];
  expensesByCategory: { category: string; amount: number }[];
}

export interface VendorPerformance {
  vendorId: string; code: string; name: string; shipments: number; delivered: number; lateDeliveries: number; onTimeRate: number;
  delayedNow: number; confirmedCost: number; accruedCost: number; qualityScore?: number; evaluations: number;
}
export interface VendorDashboard { generatedAtUtc: string; currency: string; vendors: VendorPerformance[]; }

export interface DashboardShipment {
  id: string; number: string; customerName: string; originCity: string; destinationCity: string; status: ShipmentStatus;
  plannedPickupDate: string; plannedDeliveryDate: string; deliveredAtUtc?: string; carrierName?: string; revenue: number; carrierCost: number;
}
