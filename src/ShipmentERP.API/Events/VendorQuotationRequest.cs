namespace ShipmentERP.API.Controllers;

public sealed partial class PurchaseRequestsController
{
    public sealed record VendorQuotationRequest(Guid VendorId, decimal Amount, string Currency, int TransitDays, DateOnly ValidUntil, string? Notes);
}
