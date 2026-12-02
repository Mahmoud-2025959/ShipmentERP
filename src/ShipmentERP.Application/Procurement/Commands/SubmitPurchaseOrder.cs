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

/// <summary>Sends a draft purchase order for approval; the approver is chosen by the configured approval policy.</summary>
public sealed record SubmitPurchaseOrderCommand(Guid PurchaseOrderId) : IRequest<SubmitPurchaseOrderResult>;

public sealed record SubmitPurchaseOrderResult(PurchaseOrderStatus Status, Guid? ApprovalRequestId, string? RequiredRole, bool AutoApproved);

internal sealed class SubmitPurchaseOrderHandler : IRequestHandler<SubmitPurchaseOrderCommand, SubmitPurchaseOrderResult>
{
    private readonly IPurchaseOrderRepository _orders;
    private readonly IApprovalWorkflow _approvals;

    public SubmitPurchaseOrderHandler(IPurchaseOrderRepository orders, IApprovalWorkflow approvals)
    {
        _orders = orders;
        _approvals = approvals;
    }

    public async Task<SubmitPurchaseOrderResult> Handle(SubmitPurchaseOrderCommand request, CancellationToken ct)
    {
        var order = await _orders.GetForUpdateAsync(request.PurchaseOrderId, ct);
        order.SubmitForApproval();

        // Policy decides who approves (seeded: below 20K Operations Manager, 20K and above General Manager).
        var approval = await _approvals.StartAsync(
            ApprovableDocumentType.PurchaseOrder, order.Id, order.Number, order.Amount, order.Currency, ct);

        if (approval is null)
            order.Approve();

        await _orders.SaveChangesAsync(ct);
        return new SubmitPurchaseOrderResult(order.Status, approval?.Id, approval?.RequiredRole, approval is null);
    }
}
