using Microsoft.EntityFrameworkCore;
using ShipmentERP.Domain.Administration;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Notifications;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Common.Interfaces;

/// <summary>
/// Unit of work over the single ERP database. Application handlers use it directly
/// (EF Core already implements repository + unit of work), the implementation lives in Infrastructure.
/// </summary>
public interface IApplicationDbContext
{
    // Organization & HR
    DbSet<Company> Companies { get; }
    DbSet<Department> Departments { get; }
    DbSet<JobPosition> JobPositions { get; }
    DbSet<Employee> Employees { get; }
    DbSet<Driver> Drivers { get; }

    // Sales & CRM
    DbSet<Customer> Customers { get; }
    DbSet<CustomerContact> CustomerContacts { get; }
    DbSet<ShipmentRequest> ShipmentRequests { get; }
    DbSet<Quotation> Quotations { get; }
    DbSet<SalesOrder> SalesOrders { get; }

    // Vendors
    DbSet<Vendor> Vendors { get; }

    // Operations
    DbSet<Shipment> Shipments { get; }
    DbSet<ShipmentTracking> ShipmentTrackingEvents { get; }

    // Approvals
    DbSet<ApprovalPolicy> ApprovalPolicies { get; }
    DbSet<ApprovalRequest> ApprovalRequests { get; }

    // Procurement
    DbSet<PurchaseRequest> PurchaseRequests { get; }
    DbSet<PurchaseOrder> PurchaseOrders { get; }
    DbSet<VendorEvaluation> VendorEvaluations { get; }

    // HR attendance, vendor and customer agreements
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<VendorContract> VendorContracts { get; }
    DbSet<CustomerContract> CustomerContracts { get; }
    DbSet<CustomerInteraction> CustomerInteractions { get; }

    // Finance
    DbSet<CustomerInvoice> CustomerInvoices { get; }
    DbSet<VendorInvoice> VendorInvoices { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Expense> Expenses { get; }

    // Notifications
    DbSet<Notification> Notifications { get; }

    // Warehouse & Inventory
    DbSet<Warehouse> Warehouses { get; }
    DbSet<InventoryItem> InventoryItems { get; }
    DbSet<InventoryMovement> InventoryMovements { get; }

    // Administration
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
