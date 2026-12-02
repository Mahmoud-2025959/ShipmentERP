using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Procurement;

/// <summary>Procurement selects the winning carrier quotation; it becomes a draft purchase order.</summary>
public sealed record SelectVendorQuotationCommand(Guid PurchaseRequestId, Guid VendorQuotationId) : IRequest<CreatedResponse>;

internal sealed class SelectVendorQuotationHandler : IRequestHandler<SelectVendorQuotationCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IPurchaseRequestRepository _requests;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly TimeProvider _timeProvider;

    public SelectVendorQuotationHandler(
        IApplicationDbContext db, IPurchaseRequestRepository requests, IDocumentNumberGenerator numbers, TimeProvider timeProvider)
    {
        _db = db;
        _requests = requests;
        _numbers = numbers;
        _timeProvider = timeProvider;
    }

    public async Task<CreatedResponse> Handle(SelectVendorQuotationCommand request, CancellationToken ct)
    {
        var purchaseRequest = await _requests.GetForUpdateAsync(request.PurchaseRequestId, ct);
        var quotation = purchaseRequest.SelectQuotation(request.VendorQuotationId, _timeProvider.UtcToday());

        var number = await _numbers.NextAsync(DocumentSequence.PurchaseOrder, ct);
        var order = PurchaseOrder.CreateFrom(purchaseRequest, quotation, number);

        _db.PurchaseOrders.Add(order);
        await _requests.SaveChangesAsync(ct);
        return new CreatedResponse(order.Id, order.Number);
    }
}
