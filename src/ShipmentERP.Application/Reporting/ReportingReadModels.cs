using ShipmentERP.Application.Warehousing;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Reporting;

// ---------- shared ----------

/// <summary>Revenue, costs and profit of a period. Profit and margin are computed by the domain (same rule as shipment profitability).</summary>
public sealed record ProfitAndLossDto(
    decimal Revenue, decimal CarrierCosts, decimal AccruedCarrierCosts, decimal OtherExpenses, decimal TotalCosts,
    decimal Profit, decimal? Margin, bool IsEstimate);

public sealed record DeliveryPerformanceDto(int Delivered, int OnTime, int Late, decimal OnTimeRate, decimal AverageDeliveryDays);

// ---------- executive ----------

public sealed record ShipmentKpisDto(int Total, int InProgress, int Delivered, int Delayed, int Cancelled);

public sealed record ReceivablesSummaryDto(decimal Outstanding, decimal Overdue, int OpenInvoices);

public sealed record PendingApprovalsByTypeDto(ApprovableDocumentType DocumentType, int Count, decimal Amount);

public sealed record ApprovalOverviewDto(int Pending, int ApprovedInPeriod, int RejectedInPeriod, IReadOnlyList<PendingApprovalsByTypeDto> PendingByType);

public sealed record SalesKpisDto(int QuotationsIssued, int QuotationsConverted, decimal ConversionRate);

public sealed record ProcurementKpisDto(int OpenPurchaseRequests, int PurchaseOrdersAwaitingApproval, int PurchaseOrdersApproved);

public sealed record WorkforceKpisDto(int ActiveEmployees, int EmployeesOnLeave, int AvailableDrivers);

public sealed record DepartmentKpisDto(
    SalesKpisDto Sales, DeliveryPerformanceDto Operations, decimal WarehouseUtilization, ProcurementKpisDto Procurement, WorkforceKpisDto Workforce);

public sealed record ExecutiveDashboardDto(
    DateTime GeneratedAtUtc, string Currency, ShipmentKpisDto Shipments, ProfitAndLossDto ProfitAndLoss,
    ReceivablesSummaryDto Receivables, decimal OutstandingPayables, ApprovalOverviewDto Approvals, DepartmentKpisDto Departments);

// ---------- operations ----------

public sealed record ShipmentStatusCountDto(ShipmentStatus Status, int Count);

public sealed record CarrierDelayDto(Guid? CarrierVendorId, string CarrierName, int DelayedNow, int LateDeliveries);

public sealed record DestinationVolumeDto(string City, string Country, int Shipments, decimal WeightKg, decimal VolumeCbm);

public sealed record OperationsDashboardDto(
    DateTime GeneratedAtUtc, IReadOnlyList<ShipmentStatusCountDto> ShipmentsByStatus, DeliveryPerformanceDto Delivery,
    IReadOnlyList<CarrierDelayDto> DelayedByCarrier, IReadOnlyList<DestinationVolumeDto> VolumeByDestination,
    IReadOnlyList<WarehouseDto> Warehouses);

// ---------- finance ----------

public sealed record MonthlyFinanceDto(int Year, int Month, decimal Revenue, decimal Expenses, decimal Profit);

public sealed record ReceivablesAgingDto(
    decimal Outstanding, decimal Current, decimal Overdue1To30, decimal Overdue31To60, decimal OverdueOver60, int OpenInvoices);

public sealed record CustomerRevenueDto(Guid CustomerId, string CustomerName, int Invoices, decimal Revenue);

public sealed record ExpenseCategoryDto(ExpenseCategory Category, decimal Amount);

public sealed record FinanceDashboardDto(
    DateTime GeneratedAtUtc, string Currency, ProfitAndLossDto ProfitAndLoss, IReadOnlyList<MonthlyFinanceDto> ByMonth,
    ReceivablesAgingDto Receivables, decimal OutstandingPayables, IReadOnlyList<CustomerRevenueDto> RevenueByCustomer,
    IReadOnlyList<ExpenseCategoryDto> ExpensesByCategory);

// ---------- vendors ----------

public sealed record VendorPerformanceDto(
    Guid VendorId, string Code, string Name, int Shipments, int Delivered, int LateDeliveries, decimal OnTimeRate, int DelayedNow,
    decimal ConfirmedCost, decimal AccruedCost, decimal? QualityScore, int Evaluations);

public sealed record VendorDashboardDto(DateTime GeneratedAtUtc, string Currency, IReadOnlyList<VendorPerformanceDto> Vendors);

// ---------- drill-down ----------

public sealed record DashboardShipmentDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, string OriginCity, string DestinationCity, ShipmentStatus Status,
    DateOnly PlannedPickupDate, DateOnly PlannedDeliveryDate, DateTime? DeliveredAtUtc, Guid? CarrierVendorId, string? CarrierName,
    decimal Revenue, decimal CarrierCost);
