namespace ShipmentERP.Infrastructure.Persistence;

/// <summary>Names of check constraints and explicitly named indexes: "{CK|IX|UX}_{Table}_{Purpose}".</summary>
internal static class ConstraintNames
{
    private const string Check = "CK";
    private const string Index = "IX";
    private const string UniqueIndex = "UX";
    private const string Separator = "_";

    private const string Range = nameof(Range);
    private const string CreditLimit = nameof(CreditLimit);
    private const string PaymentTerms = nameof(PaymentTerms);
    private const string Dates = nameof(Dates);
    private const string Delivered = nameof(Delivered);
    private const string Owner = nameof(Owner);
    private const string TaxRate = nameof(TaxRate);
    private const string Total = nameof(Total);
    private const string Quantity = nameof(Quantity);
    private const string Document = nameof(Document);
    private const string PendingPerDocument = nameof(PendingPerDocument);
    private const string Primary = nameof(Primary);
    private const string Active = nameof(Active);
    private const string ActivePerShipment = nameof(ActivePerShipment);
    private const string ActivePerRequest = nameof(ActivePerRequest);
    private const string Amount = nameof(Amount);
    private const string TransitDays = nameof(TransitDays);
    private const string Selected = nameof(Selected);
    private const string AmountPaid = nameof(AmountPaid);
    private const string ActivePerPurchaseOrder = nameof(ActivePerPurchaseOrder);
    private const string Target = nameof(Target);
    private const string Capacity = nameof(Capacity);
    private const string Volume = nameof(Volume);
    private const string Scores = nameof(Scores);
    private const string PerPurchaseOrder = nameof(PerPurchaseOrder);
    private const string Times = nameof(Times);
    private const string Period = nameof(Period);
    private const string Rate = nameof(Rate);
    private const string Discount = nameof(Discount);

    public const string ApprovalPoliciesRange = Check + Separator + Tables.ApprovalPolicies + Separator + Range;
    public const string CustomersCreditLimit = Check + Separator + Tables.Customers + Separator + CreditLimit;
    public const string CustomersPaymentTerms = Check + Separator + Tables.Customers + Separator + PaymentTerms;
    public const string ShipmentsDates = Check + Separator + Tables.Shipments + Separator + Dates;
    public const string ShipmentsDelivered = Check + Separator + Tables.Shipments + Separator + Delivered;
    public const string DriversOwner = Check + Separator + Tables.Drivers + Separator + Owner;
    public const string QuotationsTaxRate = Check + Separator + Tables.Quotations + Separator + TaxRate;
    public const string QuotationsTotal = Check + Separator + Tables.Quotations + Separator + Total;
    public const string QuotationLinesQuantity = Check + Separator + Tables.QuotationLines + Separator + Quantity;

    public const string ApprovalRequestsDocument = Index + Separator + Tables.ApprovalRequests + Separator + Document;
    public const string ApprovalRequestsPendingPerDocument = UniqueIndex + Separator + Tables.ApprovalRequests + Separator + PendingPerDocument;
    public const string CustomerContactsPrimary = UniqueIndex + Separator + Tables.CustomerContacts + Separator + Primary;
    public const string ShipmentAssignmentsActive = UniqueIndex + Separator + Tables.ShipmentAssignments + Separator + Active;

    public const string VendorQuotationsAmount = Check + Separator + Tables.VendorQuotations + Separator + Amount;
    public const string VendorQuotationsTransitDays = Check + Separator + Tables.VendorQuotations + Separator + TransitDays;
    public const string PurchaseOrdersAmount = Check + Separator + Tables.PurchaseOrders + Separator + Amount;
    public const string PurchaseRequestsActivePerShipment = UniqueIndex + Separator + Tables.PurchaseRequests + Separator + ActivePerShipment;
    public const string VendorQuotationsSelected = UniqueIndex + Separator + Tables.VendorQuotations + Separator + Selected;
    public const string PurchaseOrdersActivePerRequest = UniqueIndex + Separator + Tables.PurchaseOrders + Separator + ActivePerRequest;
    public const string VendorEvaluationsScores = Check + Separator + Tables.VendorEvaluations + Separator + Scores;
    public const string VendorEvaluationsPerPurchaseOrder = UniqueIndex + Separator + Tables.VendorEvaluations + Separator + PerPurchaseOrder;

    public const string AttendanceRecordsTimes = Check + Separator + Tables.AttendanceRecords + Separator + Times;
    public const string VendorContractsPeriod = Check + Separator + Tables.VendorContracts + Separator + Period;
    public const string VendorServiceRatesRate = Check + Separator + Tables.VendorServiceRates + Separator + Rate;
    public const string VendorServiceRatesTransitDays = Check + Separator + Tables.VendorServiceRates + Separator + TransitDays;
    public const string CustomerContractsPeriod = Check + Separator + Tables.CustomerContracts + Separator + Period;
    public const string CustomerContractsDiscount = Check + Separator + Tables.CustomerContracts + Separator + Discount;

    public const string CustomerInvoicesAmountPaid = Check + Separator + Tables.CustomerInvoices + Separator + AmountPaid;
    public const string CustomerInvoicesDates = Check + Separator + Tables.CustomerInvoices + Separator + Dates;
    public const string CustomerInvoicesTotal = Check + Separator + Tables.CustomerInvoices + Separator + Total;
    public const string CustomerInvoicesActivePerShipment = UniqueIndex + Separator + Tables.CustomerInvoices + Separator + ActivePerShipment;
    public const string VendorInvoicesAmountPaid = Check + Separator + Tables.VendorInvoices + Separator + AmountPaid;
    public const string VendorInvoicesDates = Check + Separator + Tables.VendorInvoices + Separator + Dates;
    public const string VendorInvoicesActivePerPurchaseOrder = UniqueIndex + Separator + Tables.VendorInvoices + Separator + ActivePerPurchaseOrder;
    public const string PaymentsAmount = Check + Separator + Tables.Payments + Separator + Amount;
    public const string PaymentsTarget = Check + Separator + Tables.Payments + Separator + Target;
    public const string ExpensesAmount = Check + Separator + Tables.Expenses + Separator + Amount;

    public const string WarehousesCapacity = Check + Separator + Tables.Warehouses + Separator + Capacity;
    public const string InventoryItemsQuantity = Check + Separator + Tables.InventoryItems + Separator + Quantity;
    public const string InventoryItemsVolume = Check + Separator + Tables.InventoryItems + Separator + Volume;
    public const string InventoryMovementsQuantity = Check + Separator + Tables.InventoryMovements + Separator + Quantity;
}
