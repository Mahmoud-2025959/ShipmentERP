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

public sealed record CancelPurchaseOrderCommand(Guid PurchaseOrderId, string Reason) : IRequest;

internal sealed class CancelPurchaseOrderValidator : AbstractValidator<CancelPurchaseOrderCommand>
{
    public CancelPurchaseOrderValidator() =>
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(PurchaseOrderFields.CancellationReason.MaxLength);
}

internal sealed class CancelPurchaseOrderHandler : IRequestHandler<CancelPurchaseOrderCommand>
{
    private readonly IPurchaseOrderRepository _orders;

    public CancelPurchaseOrderHandler(IPurchaseOrderRepository orders) => _orders = orders;

    public async Task Handle(CancelPurchaseOrderCommand request, CancellationToken ct)
    {
        var order = await _orders.GetForUpdateAsync(request.PurchaseOrderId, ct);
        order.Cancel(request.Reason);
        await _orders.SaveChangesAsync(ct);
    }
}
