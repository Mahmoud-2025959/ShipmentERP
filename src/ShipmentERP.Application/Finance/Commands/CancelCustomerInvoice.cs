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

public sealed record CancelCustomerInvoiceCommand(Guid CustomerInvoiceId, string Reason) : IRequest;

internal sealed class CancelCustomerInvoiceValidator : AbstractValidator<CancelCustomerInvoiceCommand>
{
    public CancelCustomerInvoiceValidator() =>
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(CustomerInvoiceFields.CancellationReason.MaxLength);
}

internal sealed class CancelCustomerInvoiceHandler : IRequestHandler<CancelCustomerInvoiceCommand>
{
    private readonly ICustomerInvoiceRepository _invoices;

    public CancelCustomerInvoiceHandler(ICustomerInvoiceRepository invoices) => _invoices = invoices;

    public async Task Handle(CancelCustomerInvoiceCommand request, CancellationToken ct)
    {
        var invoice = await _invoices.GetForUpdateAsync(request.CustomerInvoiceId, ct);
        invoice.Cancel(request.Reason);
        await _invoices.SaveChangesAsync(ct);
    }
}
