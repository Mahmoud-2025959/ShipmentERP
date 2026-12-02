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
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Finance;

/// <summary>
/// Step 15: Procurement records the carrier's bill against the approved purchase order (segregation of duties:
/// Procurement records it, Finance approves and pays it). The approver comes from the vendor-invoice approval policy.
/// </summary>
public sealed record ReceiveVendorInvoiceCommand(
    Guid PurchaseOrderId, string VendorReference, decimal Amount, DateOnly InvoiceDate, DateOnly DueDate)
    : IRequest<ReceiveVendorInvoiceResult>;

public sealed record ReceiveVendorInvoiceResult(
    Guid Id, string Number, VendorInvoiceStatus Status, Guid? ApprovalRequestId, string? RequiredRole, bool AutoApproved);

internal sealed class ReceiveVendorInvoiceValidator : AbstractValidator<ReceiveVendorInvoiceCommand>
{
    public ReceiveVendorInvoiceValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty();
        RuleFor(x => x.VendorReference).NotEmpty().MaximumLength(VendorInvoiceFields.VendorReference.MaxLength);
        RuleFor(x => x.Amount).GreaterThan(decimal.Zero);
        RuleFor(x => x.DueDate).GreaterThanOrEqualTo(x => x.InvoiceDate).WithMessage(InvoiceErrors.DueBeforeIssue.Message);
    }
}

internal sealed class ReceiveVendorInvoiceHandler : IRequestHandler<ReceiveVendorInvoiceCommand, ReceiveVendorInvoiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly IApprovalWorkflow _approvals;

    public ReceiveVendorInvoiceHandler(IApplicationDbContext db, IDocumentNumberGenerator numbers, IApprovalWorkflow approvals)
    {
        _db = db;
        _numbers = numbers;
        _approvals = approvals;
    }

    public async Task<ReceiveVendorInvoiceResult> Handle(ReceiveVendorInvoiceCommand request, CancellationToken ct)
    {
        var order = await _db.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == request.PurchaseOrderId, ct)
            ?? throw NotFoundException.For<PurchaseOrder>(request.PurchaseOrderId);

        var reference = request.VendorReference.Trim();
        if (await _db.VendorInvoices.AnyAsync(i => i.VendorId == order.VendorId && i.VendorReference == reference, ct))
            throw new BusinessRuleException(VendorInvoiceErrors.DuplicateVendorReference(reference));

        var number = await _numbers.NextAsync(DocumentSequence.VendorInvoice, ct);
        var invoice = VendorInvoice.Receive(number, reference, order, request.Amount, request.InvoiceDate, request.DueDate);
        _db.VendorInvoices.Add(invoice);

        var approval = await _approvals.StartAsync(
            ApprovableDocumentType.VendorInvoice, invoice.Id, invoice.Number, invoice.Total, invoice.Currency, ct);
        if (approval is null)
            invoice.Approve();

        await _db.SaveChangesAsync(ct);
        return new ReceiveVendorInvoiceResult(invoice.Id, invoice.Number, invoice.Status, approval?.Id, approval?.RequiredRole, approval is null);
    }
}
