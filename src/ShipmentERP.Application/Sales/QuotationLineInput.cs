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

public sealed record QuotationLineInput(ChargeType ChargeType, string Description, decimal Quantity, decimal UnitPrice);

internal sealed class QuotationLineValidator : AbstractValidator<QuotationLineInput>
{
    public QuotationLineValidator()
    {
        RuleFor(x => x.ChargeType).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(QuotationLineFields.Description.MaxLength);
        RuleFor(x => x.Quantity).GreaterThan(decimal.Zero);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(decimal.Zero);
    }
}
