using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Infrastructure.Persistence.Seed;

/// <summary>
/// Six months of realistic history so the BI dashboards show real aggregates. Every record is produced through the
/// domain model (request → quotation → order → shipment → purchase order → delivery → invoices → payments), exactly as
/// the live workflow would, and numbered by the real document sequences. Domain events are cleared before saving:
/// history must not send e-mails or trigger the automatic invoicing a second time.
/// </summary>
public sealed class DemoHistorySeeder
{
    private const int RandomSeed = 2026;
    private const int ShipmentCount = 60;
    private const int HistoryDays = 180;
    private const int DaysBetweenShipments = 3;
    private const int FutureShipments = 3;
    private const int CancelEvery = 17;
    private const int OwnFleetEvery = 3;
    private const int LateEvery = 5;
    private const int EvaluateEvery = 2;
    private const int UnpaidEvery = 4;
    private const int PartiallyPaidEvery = 7;
    private const int QuoteLeadDays = 3;
    private const int QuoteValidityDays = 14;
    private const int VendorPaymentTermsDays = 30;
    private const int VendorInvoiceDelayDays = 2;
    private const int PayBeforeDueDays = 3;
    private const int HistoryMonths = 6;
    private const decimal TaxRate = 0.14m;
    private const decimal HandlingPerPiece = 25m;
    private const decimal CarrierShareOfFreight = 0.7m;
    private const decimal CompetingQuoteMarkup = 1.12m;
    private const decimal PartialPaymentShare = 0.5m;
    private const decimal FuelPerKg = 0.35m;
    private const decimal TollsPerTrip = 180m;
    private const decimal MonthlyRent = 25_000m;
    private const int MorningHour = 9;
    private const int NoonHour = 12;
    private const int AfternoonHour = 15;
    private const int EveningHour = 18;

    private static readonly (string City, decimal RatePerKg)[] Destinations =
    {
        ("Cairo", 4.0m), ("Alexandria", 4.5m), ("Suez", 5.0m), ("Hurghada", 7.5m), ("Tanta", 3.5m),
        ("Ismailia", 4.8m), ("Aswan", 9.0m), ("Port Said", 5.2m), ("Mansoura", 4.2m), ("Luxor", 8.5m)
    };

    private static readonly (string Description, decimal WeightKg, decimal VolumeCbm, int Pieces)[] Cargoes =
    {
        ("Consumer electronics, palletised", 1_800m, 9m, 36),
        ("Cotton fabric rolls", 2_600m, 14m, 120),
        ("Cold-chain pharmaceuticals", 900m, 5m, 60),
        ("Packaged food, dry goods", 3_200m, 12m, 160)
    };

    private readonly AppDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DemoHistorySeeder> _logger;

    public DemoHistorySeeder(AppDbContext db, IDocumentNumberGenerator numbers, TimeProvider timeProvider, ILogger<DemoHistorySeeder> logger)
    {
        _db = db;
        _numbers = numbers;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        if (await _db.Expenses.AnyAsync(e => e.Description == SeedCodes.HistoryMarker, ct))
            return;

        var customers = await _db.Customers.OrderBy(c => c.Code).ToListAsync(ct);
        var carriers = await _db.Vendors.Where(v => v.Type == VendorType.Carrier && v.Status == VendorStatus.Approved).OrderBy(v => v.Code).ToListAsync(ct);
        var storageProvider = await _db.Vendors.FirstOrDefaultAsync(v => v.Code == SeedCodes.StorageProvider, ct);
        var drivers = await _db.Drivers.ToListAsync(ct);
        var warehouses = await _db.Warehouses.Where(w => w.IsActive).OrderBy(w => w.Code).ToListAsync(ct);
        var currency = await _db.Companies.Select(c => c.BaseCurrency).FirstOrDefaultAsync(ct);
        var ownDrivers = drivers.Where(d => d.Type == DriverType.Internal).ToList();

        if (customers.Count == 0 || carriers.Count == 0 || ownDrivers.Count == 0 || warehouses.Count == 0 || storageProvider is null || currency is null)
            return;

        _logger.LogInformation("Seeding {Count} historical shipments for the BI dashboards", ShipmentCount);

        var random = new Random(RandomSeed);
        var today = _timeProvider.UtcToday();
        var firstPickup = today.AddDays(-HistoryDays);

        for (var i = 0; i < ShipmentCount; i++)
        {
            var pickup = i < ShipmentCount - FutureShipments
                ? firstPickup.AddDays(i * DaysBetweenShipments)
                : today.AddDays(i - ShipmentCount + FutureShipments + 1);
            var carrier = i % OwnFleetEvery == 0 ? null : carriers[i % carriers.Count];
            var driver = carrier is null
                ? ownDrivers[i % ownDrivers.Count]
                : drivers.FirstOrDefault(d => d.CarrierVendorId == carrier.Id) ?? ownDrivers[i % ownDrivers.Count];

            await SeedShipmentAsync(
                new HistoryCase(i, customers[i % customers.Count], carrier, driver, warehouses[i % warehouses.Count], pickup, today, currency, random), ct);
            ClearDomainEvents();
            await _db.SaveChangesAsync(ct);
        }

        SeedOverheads(storageProvider, today, currency);
        ClearDomainEvents();
        await _db.SaveChangesAsync(ct);
    }

    private sealed record HistoryCase(
        int Index, Customer Customer, Vendor? Carrier, Driver Driver, Warehouse Warehouse, DateOnly Pickup, DateOnly Today, string Currency, Random Random)
    {
        public bool IsCancelled => Index % CancelEvery == CancelEvery - 1;
        public bool IsLate => Index % LateEvery == LateEvery - 1 || (Carrier is not null && Index % (LateEvery + 2) == 0);
    }

    private async Task SeedShipmentAsync(HistoryCase c, CancellationToken ct)
    {
        var cargoSpec = Cargoes[c.Index % Cargoes.Length];
        var destination = Destinations[(c.Index * 7 + 3) % Destinations.Length];
        var origin = Address.Create(c.Warehouse.Address.Line1, c.Warehouse.Address.City, c.Warehouse.Address.Country);
        if (origin.City == destination.City)
            destination = Destinations[(Array.IndexOf(Destinations, destination) + 1) % Destinations.Length];

        var cargo = Cargo.Create(cargoSpec.Description, cargoSpec.WeightKg, cargoSpec.VolumeCbm, cargoSpec.Pieces);
        var to = Address.Create(c.Customer.BillingAddress.Line1, destination.City, c.Customer.BillingAddress.Country);
        var transitDays = 1 + c.Random.Next(3);
        var quoteDay = c.Pickup.AddDays(-QuoteLeadDays);
        var at = (DateOnly day, int hour) => day.ToDateTime(new TimeOnly(hour, default), DateTimeKind.Utc);

        // Sales: request → quotation (approved) → sales order
        var request = ShipmentRequest.Create(
            await _numbers.NextAsync(DocumentSequence.ShipmentRequest, ct), c.Customer.Id, null, origin, to, cargo, c.Pickup, null);
        var quotation = Quotation.CreateFor(
            request, await _numbers.NextAsync(DocumentSequence.Quotation, ct), c.Currency, quoteDay.AddDays(QuoteValidityDays), TaxRate);
        var freight = Math.Round(cargo.WeightKg * destination.RatePerKg, 2);
        quotation.AddLine(ChargeType.Freight, cargoSpec.Description, 1, freight);
        quotation.AddLine(ChargeType.Handling, cargoSpec.Description, cargo.Pieces, HandlingPerPiece);
        quotation.SubmitForApproval(quoteDay);
        quotation.Approve();
        var order = SalesOrder.CreateFromQuotation(quotation, request, await _numbers.NextAsync(DocumentSequence.SalesOrder, ct));
        _db.AddRange(request, quotation, order);

        // Operations
        var shipment = Shipment.CreateFromSalesOrder(
            order, await _numbers.NextAsync(DocumentSequence.Shipment, ct), c.Pickup, c.Pickup.AddDays(transitDays), at(quoteDay, MorningHour));
        _db.Add(shipment);

        if (c.IsCancelled)
        {
            shipment.Cancel(SeedTexts.CancelledByCustomer, at(quoteDay, AfternoonHour));
            return;
        }

        PurchaseOrder? purchaseOrder = null;
        if (c.Carrier is not null)
            purchaseOrder = await BuyCarrierAsync(c, shipment, freight, transitDays, quoteDay, ct);

        shipment.Assign(c.Carrier?.Id, c.Driver.Id, null, at(quoteDay, AfternoonHour));
        if (c.Pickup > c.Today)
            return;

        // Warehouse dispatch and transport
        shipment.AllocateWarehouse(c.Warehouse.Id);
        shipment.Dispatch(c.Warehouse.Address.City, at(c.Pickup, MorningHour));
        shipment.MarkInTransit(null, null, at(c.Pickup, NoonHour));

        var deliveryDay = shipment.PlannedDeliveryDate.AddDays(c.IsLate ? 1 + c.Random.Next(2) : default);
        if (c.IsLate && shipment.PlannedDeliveryDate <= c.Today)
            shipment.ReportDelay(SeedTexts.DelayReason, null, null, at(shipment.PlannedDeliveryDate, EveningHour));
        if (deliveryDay > c.Today)
            return;

        shipment.MarkOutForDelivery(destination.City, at(deliveryDay, MorningHour));
        shipment.ConfirmDelivery(SeedTexts.ReceivedBy, null, destination.City, at(deliveryDay, AfternoonHour));
        order.Complete();

        AddOwnFleetCosts(c, shipment, cargo);
        await InvoiceCustomerAsync(c, shipment, order, deliveryDay, ct);
        if (purchaseOrder is not null)
            await SettleCarrierAsync(c, purchaseOrder, deliveryDay, ct);
    }

    private async Task<PurchaseOrder> BuyCarrierAsync(
        HistoryCase c, Shipment shipment, decimal freight, int transitDays, DateOnly quoteDay, CancellationToken ct)
    {
        var carrier = c.Carrier!;
        shipment.RequireExternalCarrier(SeedTexts.NoOwnTruck, quoteDay.ToDateTime(new TimeOnly(MorningHour, default), DateTimeKind.Utc));

        var purchaseRequest = PurchaseRequest.Open(await _numbers.NextAsync(DocumentSequence.PurchaseRequest, ct), shipment.Id, SeedTexts.NoOwnTruck);
        var cost = Math.Round(freight * CarrierShareOfFreight, 2);
        var winning = purchaseRequest.AddQuotation(carrier.Id, cost, c.Currency, transitDays, quoteDay.AddDays(QuoteValidityDays), null, quoteDay);
        var competitor = await _db.Vendors.Where(v => v.Type == VendorType.Carrier && v.Status == VendorStatus.Approved && v.Id != carrier.Id)
            .Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
        if (competitor is { } competitorId)
            purchaseRequest.AddQuotation(
                competitorId, Math.Round(cost * CompetingQuoteMarkup, 2), c.Currency, transitDays, quoteDay.AddDays(QuoteValidityDays), null, quoteDay);
        purchaseRequest.SelectQuotation(winning.Id, quoteDay);

        var purchaseOrder = PurchaseOrder.CreateFrom(purchaseRequest, winning, await _numbers.NextAsync(DocumentSequence.PurchaseOrder, ct));
        purchaseOrder.SubmitForApproval();
        purchaseOrder.Approve();
        _db.AddRange(purchaseRequest, purchaseOrder);
        return purchaseOrder;
    }

    private void AddOwnFleetCosts(HistoryCase c, Shipment shipment, Cargo cargo)
    {
        if (c.Carrier is not null)
            return;

        _db.Expenses.Add(Expense.Record(
            shipment.Id, null, ExpenseCategory.Fuel, SeedTexts.Fuel, Math.Round(cargo.WeightKg * FuelPerKg, 2), c.Currency, c.Pickup));
        _db.Expenses.Add(Expense.Record(shipment.Id, null, ExpenseCategory.Tolls, SeedTexts.Tolls, TollsPerTrip, c.Currency, c.Pickup));
    }

    private async Task InvoiceCustomerAsync(HistoryCase c, Shipment shipment, SalesOrder order, DateOnly deliveryDay, CancellationToken ct)
    {
        var invoice = CustomerInvoice.IssueForDeliveredShipment(
            await _numbers.NextAsync(DocumentSequence.CustomerInvoice, ct), shipment, order, deliveryDay, c.Customer.PaymentTermsDays);
        _db.CustomerInvoices.Add(invoice);

        // Most customers pay a few days before the due date; some invoices stay open or partly paid (receivables, aging).
        var paidOn = invoice.DueDate.AddDays(-PayBeforeDueDays);
        if (paidOn > c.Today || c.Index % UnpaidEvery == 0)
            return;

        var amount = c.Index % PartiallyPaidEvery == 0 ? Math.Round(invoice.Total * PartialPaymentShare, 2) : invoice.Total;
        _db.Payments.Add(Payment.Receive(
            await _numbers.NextAsync(DocumentSequence.Payment, ct), invoice, amount, c.Currency, PaymentMethod.BankTransfer, paidOn, invoice.Number));
    }

    private async Task SettleCarrierAsync(HistoryCase c, PurchaseOrder purchaseOrder, DateOnly deliveryDay, CancellationToken ct)
    {
        var invoiceDate = deliveryDay.AddDays(VendorInvoiceDelayDays);
        if (invoiceDate > c.Today)
            return;   // not invoiced yet: the cost stays an accrual on the approved purchase order

        var invoice = VendorInvoice.Receive(
            await _numbers.NextAsync(DocumentSequence.VendorInvoice, ct), purchaseOrder.Number, purchaseOrder, purchaseOrder.Amount,
            invoiceDate, invoiceDate.AddDays(VendorPaymentTermsDays));
        invoice.Approve();
        _db.VendorInvoices.Add(invoice);

        if (c.Index % EvaluateEvery == 0)
        {
            var onTime = c.IsLate ? VendorEvaluation.MinScore + 1 : VendorEvaluation.MaxScore;
            _db.VendorEvaluations.Add(VendorEvaluation.Record(
                c.Carrier!.Id, purchaseOrder, invoiceDate, onTime, VendorEvaluation.MaxScore - c.Random.Next(2), VendorEvaluation.MaxScore - 1, null));
        }

        var paidOn = invoice.DueDate.AddDays(-PayBeforeDueDays);
        if (paidOn > c.Today)
            return;

        _db.Payments.Add(Payment.Pay(
            await _numbers.NextAsync(DocumentSequence.Payment, ct), invoice, invoice.Total, c.Currency, PaymentMethod.BankTransfer, paidOn, invoice.Number));
    }

    /// <summary>Monthly rent of the rented warehouse: an overhead that belongs to no shipment.</summary>
    private void SeedOverheads(Vendor storageProvider, DateOnly today, string currency)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        for (var m = HistoryMonths - 1; m >= 0; m--)
            _db.Expenses.Add(Expense.Record(
                null, storageProvider.Id, ExpenseCategory.Storage, SeedCodes.HistoryMarker, MonthlyRent, currency, thisMonth.AddMonths(-m)));
    }

    private void ClearDomainEvents()
    {
        foreach (var entry in _db.ChangeTracker.Entries<Entity>())
            entry.Entity.ClearDomainEvents();
    }
}

/// <summary>Free texts written into the demo history.</summary>
internal static class SeedTexts
{
    public const string CancelledByCustomer = "Cancelled by the customer before pick-up";
    public const string NoOwnTruck = "No own truck available on the pick-up date";
    public const string DelayReason = "Road closure and congestion on the route";
    public const string ReceivedBy = "Receiving warehouse supervisor";
    public const string Fuel = "Diesel for own-fleet trip";
    public const string Tolls = "Highway tolls";
    public const string VolumeDiscountTerms = "Volume discount on all road freight; monthly invoicing.";
    public const string ColdChainTerms = "Temperature-controlled transport with data-logger reports.";
    public const string QuarterlyReview = "Quarterly service review";
    public const string QuarterlyReviewNotes = "Reviewed on-time performance and next quarter's volumes.";
    public const string DelayEnquiry = "Enquiry about a delayed delivery";
    public const string SickDay = "Sick day";
}
