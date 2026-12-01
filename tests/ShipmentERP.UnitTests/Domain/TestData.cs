using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.UnitTests.Domain;

internal static class TestData
{
    public static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    public static ShipmentRequest Request(Guid? customerId = null) => ShipmentRequest.Create(
        "SR-2026-000001",
        customerId ?? Guid.NewGuid(),
        null,
        Address.Create("10 Port Said St", "Alexandria", "Egypt"),
        Address.Create("5 Tahrir Sq", "Cairo", "Egypt"),
        Cargo.Create("Electronics", 1200m, 8m, 40),
        Today.AddDays(3),
        null);

    public static Quotation DraftQuotation(ShipmentRequest? request = null)
    {
        var quotation = Quotation.CreateFor(request ?? Request(), "QT-2026-000001", "EGP", Today.AddDays(14), 0.14m);
        quotation.AddLine(ChargeType.Freight, "Road freight ALX-CAI", 1, 10_000m);
        quotation.AddLine(ChargeType.Handling, "Loading / unloading", 2, 750m);
        return quotation;
    }

    public static (ShipmentRequest Request, Quotation Quotation, SalesOrder Order) ConfirmedOrder()
    {
        var request = Request();
        var quotation = DraftQuotation(request);
        quotation.SubmitForApproval(Today);
        quotation.Approve();
        var order = SalesOrder.CreateFromQuotation(quotation, request, "SO-2026-000001");
        return (request, quotation, order);
    }
}
