using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Application.Common.Validation;

namespace ShipmentERP.Application.Sales;

internal sealed class CargoValidator : AbstractValidator<CargoDto>
{
    public CargoValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(CargoFields.Description.MaxLength);
        RuleFor(x => x.WeightKg).GreaterThan(decimal.Zero);
        RuleFor(x => x.VolumeCbm).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(x => x.Pieces).GreaterThan(default(int));
    }
}
