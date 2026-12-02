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

public sealed record ContactInput(string FullName, string Email, string? Phone, string? JobTitle, bool IsPrimary);

internal sealed class ContactValidator : AbstractValidator<ContactInput>
{
    public ContactValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(CustomerContactFields.FullName.MaxLength);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}
