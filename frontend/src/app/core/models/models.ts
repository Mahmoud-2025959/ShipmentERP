import {
  ApprovableDocumentType, ApprovalStatus, AttendanceStatus, CustomerInvoiceStatus, EmploymentStatus, InventoryMovementType,
  PaymentMethod, PurchaseOrderStatus, PurchaseRequestStatus, QuotationStatus, ShipmentStatus, VendorInvoiceStatus, VendorType, ChargeType
} from './enums';

/** Read models returned by the API (camelCase JSON of the server DTOs). */
export interface PagedResult<T> { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number; }
export interface CreatedResponse { id: string; number?: string; }
export interface Address { line1: string; city: string; country: string; postalCode?: string | null; }
export interface Cargo { description: string; weightKg: number; volumeCbm: number; pieces: number; }

export interface AuthResult {
  accessToken: string; expiresAtUtc: string; userId: string; email: string; fullName: string;
  departmentId: string | null; roles: string[]; permissions: string[];
}

// Sales & CRM
export interface CustomerListItem { id: string; code: string; name: string; email: string; phone?: string; city: string; isActive: boolean; }
export interface ShipmentRequestItem {
  id: string; number: string; customerId: string; customerName: string; origin: Address; destination: Address; cargo: Cargo;
  requestedPickupDate: string; notes?: string; status: string; createdAtUtc: string;
}
export interface QuotationListItem {
  id: string; number: string; customerId: string; customerName: string; shipmentRequestNumber: string;
  currency: string; total: number; status: QuotationStatus; validUntil: string; createdAtUtc: string;
}
export interface QuotationLine { id: string; chargeType: ChargeType; description: string; quantity: number; unitPrice: number; lineTotal: number; }
export interface QuotationDetails extends Omit<QuotationListItem, 'createdAtUtc'> {
  shipmentRequestId: string; taxRate: number; subtotal: number; taxAmount: number; rejectionReason?: string;
  salesOrderId?: string; pendingApprovalId?: string; pendingApprovalRole?: string; lines: QuotationLine[];
}
export interface SubmitResult { status: string; approvalRequestId?: string; requiredRole?: string; autoApproved: boolean; }
export interface SalesOrder {
  id: string; number: string; quotationNumber: string; customerId: string; customerName: string; origin: Address; destination: Address;
  currency: string; subtotal: number; taxAmount: number; total: number; status: string; shipmentId?: string; shipmentNumber?: string; createdAtUtc: string;
}

// Operations
export interface ShipmentListItem {
  id: string; number: string; salesOrderNumber: string; customerId: string; customerName: string; originCity: string; destinationCity: string;
  status: ShipmentStatus; plannedPickupDate: string; plannedDeliveryDate: string; deliveredAtUtc?: string; requiresExternalCarrier: boolean; carrierName?: string;
}
export interface TrackingEvent { status: ShipmentStatus; location?: string; note?: string; occurredAtUtc: string; }
export interface Assignment {
  id: string; carrierVendorId?: string; carrierName?: string; driverId: string; driverName: string; vehiclePlate?: string;
  assignedAtUtc: string; releasedAtUtc?: string; isActive: boolean;
}
export interface ShipmentDetails {
  id: string; number: string; salesOrderId: string; salesOrderNumber: string; customerId: string; customerName: string;
  origin: Address; destination: Address; cargo: Cargo; plannedPickupDate: string; plannedDeliveryDate: string;
  dispatchedAtUtc?: string; deliveredAtUtc?: string; status: ShipmentStatus; isLate: boolean; requiresExternalCarrier: boolean;
  originWarehouseId?: string; delayReason?: string; receivedByName?: string; proofOfDeliveryReference?: string; cancellationReason?: string;
  allowedNextStatuses: ShipmentStatus[]; tracking: TrackingEvent[]; assignments: Assignment[];
}
export interface Driver { id: string; type: string; name: string; carrierName?: string; licenseNumber: string; licenseExpiry: string; isAvailable: boolean; }
export interface Profitability {
  shipmentId: string; shipmentNumber: string; revenue: number; revenueIsInvoiced: boolean; carrierCost: number; carrierCostIsEstimated: boolean;
  expenses: number; totalCost: number; profit: number; margin?: number; isEstimate: boolean;
}

// Warehouse
export interface Warehouse {
  id: string; code: string; name: string; address: Address; capacityCbm: number; usedCbm: number; freeCbm: number; utilization: number;
  itemCount: number; providerVendorId?: string; isActive: boolean;
}
export interface InventoryItem {
  id: string; warehouseId: string; warehouseCode: string; customerId: string; customerName: string; sku: string; description: string;
  quantityOnHand: number; volumePerUnitCbm: number; volumeOnHandCbm: number;
}
export interface WarehouseAvailability { warehouse: Warehouse; items: InventoryItem[]; }
export interface InventoryMovement {
  id: string; inventoryItemId: string; sku: string; warehouseId: string; type: InventoryMovementType; quantityChange: number;
  shipmentId?: string; shipmentNumber?: string; reference?: string; reason?: string; occurredAtUtc: string;
}

// Procurement & vendors
export interface PurchaseRequestItem { id: string; number: string; shipmentId: string; shipmentNumber: string; status: PurchaseRequestStatus; quotationCount: number; createdAtUtc: string; }
export interface VendorQuotation { id: string; vendorId: string; vendorName: string; amount: number; currency: string; transitDays: number; validUntil: string; notes?: string; isSelected: boolean; }
export interface PurchaseRequestDetails extends PurchaseRequestItem {
  reason: string; cancellationReason?: string; quotations: VendorQuotation[]; activePurchaseOrderId?: string; activePurchaseOrderNumber?: string;
}
export interface PurchaseOrder {
  id: string; number: string; purchaseRequestNumber: string; shipmentId: string; shipmentNumber: string; vendorId: string; vendorName: string;
  amount: number; currency: string; status: PurchaseOrderStatus; rejectionReason?: string; pendingApprovalRole?: string; createdAtUtc: string;
}
export interface Vendor { id: string; code: string; name: string; type: VendorType; status: string; email: string; phone?: string; city: string; blockReason?: string; }
export interface VendorServiceRate { id: string; originCity: string; destinationCity: string; ratePerKg: number; minimumCharge: number; transitDays: number; }
export interface VendorContract {
  id: string; number: string; vendorId: string; vendorName: string; startDate: string; endDate: string; paymentTermsDays: number;
  currency: string; status: string; isEffective: boolean; terminationReason?: string; rates: VendorServiceRate[];
}

// Finance
export interface CustomerInvoice {
  id: string; number: string; customerId: string; customerName: string; shipmentId: string; shipmentNumber: string; currency: string;
  subtotal: number; taxAmount: number; total: number; amountPaid: number; outstanding: number; invoiceDate: string; dueDate: string;
  status: CustomerInvoiceStatus; isOverdue: boolean;
}
export interface VendorInvoice {
  id: string; number: string; vendorReference: string; vendorName: string; purchaseOrderNumber: string; shipmentNumber: string; currency: string;
  total: number; amountPaid: number; outstanding: number; invoiceDate: string; dueDate: string; status: VendorInvoiceStatus; pendingApprovalRole?: string;
}
export interface PaymentRequest { amount: number; currency: string; method: PaymentMethod; paidOn: string; reference?: string; }

// HR
export interface Employee { id: string; employeeNumber: string; fullName: string; email: string; department: string; jobTitle: string; status: EmploymentStatus; }
export interface EmployeeAttendance {
  employeeId: string; employeeName: string; departmentName: string; present: number; late: number; absent: number; onLeave: number;
  workedHours: number; attendanceRate: number;
}
export interface AttendanceOverview { from: string; to: string; employees: EmployeeAttendance[]; }
export interface AttendanceRecord {
  id: string; employeeId: string; employeeName: string; departmentName: string; workDate: string; status: AttendanceStatus;
  checkInUtc?: string; checkOutUtc?: string; workedHours: number; note?: string;
}

// Administration
export interface ApprovalRequest {
  id: string; documentType: ApprovableDocumentType; documentId: string; documentNumber: string; amount: number; currency: string;
  requiredRole: string; status: ApprovalStatus; requestedAtUtc: string; decidedAtUtc?: string; decisionComment?: string;
}
export interface ApprovalPolicy {
  id: string; name: string; documentType: ApprovableDocumentType; minAmount: number; maxAmount?: number; requiredRole: string;
  approverDepartmentId?: string; approverDepartmentName?: string; isActive: boolean;
}
export interface AuditLog {
  id: number; timestampUtc: string; userName?: string; action: string; entityName: string; entityId: string; changedColumns?: string;
}
