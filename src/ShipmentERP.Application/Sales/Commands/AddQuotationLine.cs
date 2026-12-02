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

public sealed record AddQuotationLineCommand(Guid QuotationId, QuotationLineInput Line) : IRequest<Guid>;

internal sealed class AddQuotationLineValidator : AbstractValidator<AddQuotationLineCommand>
{
    public AddQuotationLineValidator() => RuleFor(x => x.Line).NotNull().SetValidator(new QuotationLineValidator());
}

internal sealed class AddQuotationLineHandler : IRequestHandler<AddQuotationLineCommand, Guid>
{
    private readonly IQuotationRepository _quotations;

    public AddQuotationLineHandler(IQuotationRepository quotations) => _quotations = quotations;

    public async Task<Guid> Handle(AddQuotationLineCommand request, CancellationToken ct)
    {
        var quotation = await _quotations.GetForUpdateAsync(request.QuotationId, ct);
        var l = request.Line;
        var line = quotation.AddLine(l.ChargeType, l.Description, l.Quantity, l.UnitPrice);
        await _quotations.SaveChangesAsync(ct);
        return line.Id;
    }
}
