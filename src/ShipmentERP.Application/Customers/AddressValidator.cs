using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Application.Customers;

internal sealed class AddressValidator : AbstractValidator<AddressDto>
{
    public AddressValidator()
    {
        RuleFor(x => x.Line1).NotEmpty().MaximumLength(AddressFields.Line1.MaxLength);
        RuleFor(x => x.City).NotEmpty().MaximumLength(AddressFields.City.MaxLength);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(AddressFields.Country.MaxLength);
        RuleFor(x => x.PostalCode).MaximumLength(AddressFields.PostalCode.MaxLength);
    }
}
