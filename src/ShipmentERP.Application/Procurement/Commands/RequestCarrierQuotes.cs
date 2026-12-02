using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Procurement;

/// <summary>
/// Step 6 through the carrier integration: asks every approved carrier that has not quoted yet for a price
/// (through <see cref="ICarrierGateway"/>) and records the answers as vendor quotations.
/// </summary>
public sealed record RequestCarrierQuotesCommand(Guid PurchaseRequestId) : IRequest<RequestCarrierQuotesResult>;

public sealed record RequestCarrierQuotesResult(int QuotationsAdded);

internal sealed class RequestCarrierQuotesHandler : IRequestHandler<RequestCarrierQuotesCommand, RequestCarrierQuotesResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IPurchaseRequestRepository _requests;
    private readonly ICarrierGateway _gateway;
    private readonly ICarrierContractRates _contracts;
    private readonly TimeProvider _timeProvider;

    public RequestCarrierQuotesHandler(
        IApplicationDbContext db, IPurchaseRequestRepository requests, ICarrierGateway gateway, ICarrierContractRates contracts,
        TimeProvider timeProvider)
    {
        _db = db;
        _requests = requests;
        _gateway = gateway;
        _contracts = contracts;
        _timeProvider = timeProvider;
    }

    public async Task<RequestCarrierQuotesResult> Handle(RequestCarrierQuotesCommand request, CancellationToken ct)
    {
        var purchaseRequest = await _requests.GetForUpdateAsync(request.PurchaseRequestId, ct);
        var alreadyQuoted = purchaseRequest.Quotations.Select(q => q.VendorId).ToList();

        var carriers = await _db.Vendors
            .Where(v => v.Type == VendorType.Carrier && v.Status == VendorStatus.Approved && !alreadyQuoted.Contains(v.Id))
            .Select(v => new CarrierAccount(v.Id, v.Code))
            .ToListAsync(ct);
        if (carriers.Count == 0)
            return new RequestCarrierQuotesResult(default);

        var shipment = await _db.Shipments.AsNoTracking().FirstAsync(s => s.Id == purchaseRequest.ShipmentId, ct);
        var currency = await _db.SalesOrders.Where(o => o.Id == shipment.SalesOrderId).Select(o => o.Currency).FirstAsync(ct);

        var today = _timeProvider.UtcToday();

        // Carriers with an effective contract covering the route quote their agreed price; the others are asked through the API.
        var contractQuotes = await _contracts.QuoteAsync(
            carriers.Select(c => c.VendorId).ToList(), shipment.Origin.City, shipment.Destination.City, shipment.Cargo.WeightKg,
            shipment.PlannedPickupDate, ct);
        foreach (var quote in contractQuotes)
            purchaseRequest.AddQuotation(
                quote.VendorId, quote.Amount, quote.Currency, quote.TransitDays, quote.ValidUntil, CarrierQuoteNotes.FromContract(quote.ContractNumber), today);

        var marketCarriers = carriers.Where(c => contractQuotes.All(q => q.VendorId != c.VendorId)).ToList();
        IReadOnlyList<CarrierRate> rates = marketCarriers.Count == 0
            ? Array.Empty<CarrierRate>()
            : await _gateway.GetRatesAsync(
                new CarrierRateRequest(shipment.Origin.City, shipment.Destination.City, shipment.Cargo.WeightKg, shipment.Cargo.VolumeCbm,
                    shipment.PlannedPickupDate, currency),
                marketCarriers, ct);

        foreach (var rate in rates)
            purchaseRequest.AddQuotation(
                rate.VendorId, rate.Amount, rate.Currency, rate.TransitDays, rate.ValidUntil, CarrierQuoteNotes.ViaGateway(rate.Reference), today);

        await _requests.SaveChangesAsync(ct);
        return new RequestCarrierQuotesResult(contractQuotes.Count + rates.Count);
    }
}

internal static class CarrierQuoteNotes
{
    public static string ViaGateway(string reference) => $"Received through the carrier rate API, reference {reference}.";

    public static string FromContract(string contractNumber) => $"Agreed rate from vendor contract {contractNumber}.";
}
