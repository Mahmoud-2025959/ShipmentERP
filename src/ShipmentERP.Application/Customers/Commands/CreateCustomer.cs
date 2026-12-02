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

public sealed record CreateCustomerCommand(
    string Code, string Name, string Email, string? Phone, string? TaxNumber, AddressDto BillingAddress,
    decimal CreditLimit, int PaymentTermsDays, IReadOnlyList<ContactInput>? Contacts) : IRequest<CreatedResponse>;

internal sealed class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(CustomerFields.Code.MaxLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(CustomerFields.Name.MaxLength);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.CreditLimit).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(x => x.PaymentTermsDays).InclusiveBetween(Customer.MinPaymentTermsDays, Customer.MaxPaymentTermsDays);
        RuleFor(x => x.BillingAddress).NotNull().SetValidator(new AddressValidator());
        RuleForEach(x => x.Contacts).SetValidator(new ContactValidator());
    }
}

internal sealed class CreateCustomerHandler : IRequestHandler<CreateCustomerCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;

    public CreateCustomerHandler(IApplicationDbContext db) => _db = db;

    public async Task<CreatedResponse> Handle(CreateCustomerCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Customers.AnyAsync(c => c.Code == code, ct))
            throw new BusinessRuleException(CustomerErrors.DuplicateCode(code));

        var customer = Customer.Create(
            code, request.Name, request.Email, request.Phone, request.BillingAddress.ToDomain(),
            request.CreditLimit, request.PaymentTermsDays, request.TaxNumber);

        foreach (var c in request.Contacts ?? Array.Empty<ContactInput>())
            customer.AddContact(c.FullName, c.Email, c.Phone, c.JobTitle, c.IsPrimary);

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(customer.Id, customer.Code);
    }
}
