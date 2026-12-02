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

public sealed record CreateQuotationCommand(
    Guid ShipmentRequestId, string Currency, DateOnly ValidUntil, decimal TaxRate, IReadOnlyList<QuotationLineInput> Lines)
    : IRequest<CreatedResponse>;

internal sealed class CreateQuotationValidator : AbstractValidator<CreateQuotationCommand>
{
    public CreateQuotationValidator()
    {
        RuleFor(x => x.ShipmentRequestId).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().Length(QuotationFields.Currency.MaxLength);
        RuleFor(x => x.TaxRate).InclusiveBetween(Quotation.MinTaxRate, Quotation.MaxTaxRate);
        RuleFor(x => x.Lines).NotNull();
        RuleForEach(x => x.Lines).SetValidator(new QuotationLineValidator());
    }
}

internal sealed class CreateQuotationHandler : IRequestHandler<CreateQuotationCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;

    public CreateQuotationHandler(IApplicationDbContext db, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(CreateQuotationCommand request, CancellationToken ct)
    {
        var shipmentRequest = await _db.ShipmentRequests.FirstOrDefaultAsync(r => r.Id == request.ShipmentRequestId, ct)
            ?? throw NotFoundException.For<ShipmentRequest>(request.ShipmentRequestId);

        var number = await _numbers.NextAsync(DocumentSequence.Quotation, ct);
        var quotation = Quotation.CreateFor(shipmentRequest, number, request.Currency, request.ValidUntil, request.TaxRate);

        foreach (var line in request.Lines)
            quotation.AddLine(line.ChargeType, line.Description, line.Quantity, line.UnitPrice);

        _db.Quotations.Add(quotation);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(quotation.Id, quotation.Number);
    }
}
