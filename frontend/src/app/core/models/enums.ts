/** Enum values as sent by the API (JsonStringEnumConverter). One const object per enum, no string literals in components. */
function values<T extends Record<string, string>>(o: T): T { return o; }

export const ShipmentStatus = values({
  Created: 'Created', AwaitingCarrier: 'AwaitingCarrier', Scheduled: 'Scheduled', Dispatched: 'Dispatched',
  InTransit: 'InTransit', Delayed: 'Delayed', OutForDelivery: 'OutForDelivery', Delivered: 'Delivered', Cancelled: 'Cancelled'
});
export type ShipmentStatus = (typeof ShipmentStatus)[keyof typeof ShipmentStatus];

export const QuotationStatus = values({
  Draft: 'Draft', PendingApproval: 'PendingApproval', Approved: 'Approved', Rejected: 'Rejected', ConvertedToOrder: 'ConvertedToOrder', Cancelled: 'Cancelled'
});
export type QuotationStatus = (typeof QuotationStatus)[keyof typeof QuotationStatus];

export const PurchaseRequestStatus = values({ Open: 'Open', Quoted: 'Quoted', Ordered: 'Ordered', Cancelled: 'Cancelled' });
export type PurchaseRequestStatus = (typeof PurchaseRequestStatus)[keyof typeof PurchaseRequestStatus];

export const PurchaseOrderStatus = values({ Draft: 'Draft', PendingApproval: 'PendingApproval', Approved: 'Approved', Rejected: 'Rejected', Cancelled: 'Cancelled' });
export type PurchaseOrderStatus = (typeof PurchaseOrderStatus)[keyof typeof PurchaseOrderStatus];

export const CustomerInvoiceStatus = values({ Issued: 'Issued', PartiallyPaid: 'PartiallyPaid', Paid: 'Paid', Cancelled: 'Cancelled' });
export type CustomerInvoiceStatus = (typeof CustomerInvoiceStatus)[keyof typeof CustomerInvoiceStatus];

export const VendorInvoiceStatus = values({ PendingApproval: 'PendingApproval', Approved: 'Approved', Rejected: 'Rejected', PartiallyPaid: 'PartiallyPaid', Paid: 'Paid' });
export type VendorInvoiceStatus = (typeof VendorInvoiceStatus)[keyof typeof VendorInvoiceStatus];

export const ApprovalStatus = values({ Pending: 'Pending', Approved: 'Approved', Rejected: 'Rejected' });
export type ApprovalStatus = (typeof ApprovalStatus)[keyof typeof ApprovalStatus];

export const ApprovableDocumentType = values({ Quotation: 'Quotation', PurchaseOrder: 'PurchaseOrder', VendorInvoice: 'VendorInvoice' });
export type ApprovableDocumentType = (typeof ApprovableDocumentType)[keyof typeof ApprovableDocumentType];

export const PaymentMethod = values({ BankTransfer: 'BankTransfer', Cash: 'Cash', Cheque: 'Cheque', Card: 'Card' });
export type PaymentMethod = (typeof PaymentMethod)[keyof typeof PaymentMethod];

export const InventoryMovementType = values({ Receipt: 'Receipt', Dispatch: 'Dispatch', Damaged: 'Damaged', Missing: 'Missing' });
export type InventoryMovementType = (typeof InventoryMovementType)[keyof typeof InventoryMovementType];

export const AttendanceStatus = values({ Present: 'Present', Late: 'Late', Absent: 'Absent', OnLeave: 'OnLeave' });
export type AttendanceStatus = (typeof AttendanceStatus)[keyof typeof AttendanceStatus];

export const EmploymentStatus = values({ Active: 'Active', OnLeave: 'OnLeave', Terminated: 'Terminated' });
export type EmploymentStatus = (typeof EmploymentStatus)[keyof typeof EmploymentStatus];

export const VendorType = values({ Carrier: 'Carrier', WarehouseProvider: 'WarehouseProvider', Supplier: 'Supplier', ServiceProvider: 'ServiceProvider' });
export type VendorType = (typeof VendorType)[keyof typeof VendorType];

export const ShipmentMetric = values({ All: 'All', InProgress: 'InProgress', Delivered: 'Delivered', Delayed: 'Delayed', Cancelled: 'Cancelled' });
export type ShipmentMetric = (typeof ShipmentMetric)[keyof typeof ShipmentMetric];

export const ChargeType = values({ Freight: 'Freight', Handling: 'Handling', Insurance: 'Insurance', Storage: 'Storage', Customs: 'Customs', Other: 'Other' });
export type ChargeType = (typeof ChargeType)[keyof typeof ChargeType];

/** Visual tone of a status badge. */
export const Tone = { success: 'success', warning: 'warning', danger: 'danger', info: 'info', neutral: '' } as const;
export type Tone = (typeof Tone)[keyof typeof Tone];

const tones: Record<string, Tone> = {
  [ShipmentStatus.Delivered]: Tone.success, [ShipmentStatus.Delayed]: Tone.danger, [ShipmentStatus.Cancelled]: Tone.neutral,
  [ShipmentStatus.InTransit]: Tone.info, [ShipmentStatus.OutForDelivery]: Tone.info, [ShipmentStatus.Dispatched]: Tone.info,
  [ShipmentStatus.AwaitingCarrier]: Tone.warning,
  [QuotationStatus.PendingApproval]: Tone.warning, [QuotationStatus.Approved]: Tone.success, [QuotationStatus.Rejected]: Tone.danger,
  [QuotationStatus.ConvertedToOrder]: Tone.success,
  [CustomerInvoiceStatus.Paid]: Tone.success, [CustomerInvoiceStatus.PartiallyPaid]: Tone.warning, [CustomerInvoiceStatus.Issued]: Tone.info,
  [ApprovalStatus.Pending]: Tone.warning, [PurchaseRequestStatus.Open]: Tone.warning, [PurchaseRequestStatus.Quoted]: Tone.info,
  [PurchaseRequestStatus.Ordered]: Tone.success,
  [AttendanceStatus.Present]: Tone.success, [AttendanceStatus.Late]: Tone.warning, [AttendanceStatus.Absent]: Tone.danger,
  [EmploymentStatus.Active]: Tone.success, [EmploymentStatus.Terminated]: Tone.danger
};

export function toneOf(status: string): Tone {
  return tones[status] ?? Tone.neutral;
}
