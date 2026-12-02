using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Sales;

public sealed record RemoveQuotationLineCommand(Guid QuotationId, Guid LineId) : IRequest;

internal sealed class RemoveQuotationLineHandler : IRequestHandler<RemoveQuotationLineCommand>
{
    private readonly IQuotationRepository _quotations;

    public RemoveQuotationLineHandler(IQuotationRepository quotations) => _quotations = quotations;

    public async Task Handle(RemoveQuotationLineCommand request, CancellationToken ct)
    {
        var quotation = await _quotations.GetForUpdateAsync(request.QuotationId, ct);
        quotation.RemoveLine(request.LineId);
        await _quotations.SaveChangesAsync(ct);
    }
}
