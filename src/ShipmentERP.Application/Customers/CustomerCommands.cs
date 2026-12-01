using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;

namespace ShipmentERP.Application.Customers;

public sealed record ContactInput(string FullName, string Email, string? Phone, string? JobTitle, bool IsPrimary);

public sealed record CreateCustomerCommand(
    string Code, string Name, string Email, string? Phone, string? TaxNumber, AddressDto BillingAddress,
    decimal CreditLimit, int PaymentTermsDays, IReadOnlyList<ContactInput>? Contacts) : IRequest<CreatedResponse>;

public sealed record UpdateCustomerCommand(Guid Id, string Name, string Email, string? Phone, AddressDto BillingAddress) : IRequest;

public sealed record AddCustomerContactCommand(Guid CustomerId, ContactInput Contact) : IRequest<CreatedResponse>;

public sealed record SetCustomerActiveCommand(Guid Id, bool IsActive) : IRequest;

internal sealed class AddressValidator : AbstractValidator<AddressDto>
{
    public AddressValidator()
    {
        RuleFor(x => x.Line1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(100);
    }
}

internal sealed class ContactValidator : AbstractValidator<ContactInput>
{
    public ContactValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}

internal sealed class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.CreditLimit).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PaymentTermsDays).InclusiveBetween(0, 365);
        RuleFor(x => x.BillingAddress).NotNull().SetValidator(new AddressValidator());
        RuleForEach(x => x.Contacts).SetValidator(new ContactValidator());
    }
}

internal sealed class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.BillingAddress).NotNull().SetValidator(new AddressValidator());
    }
}

internal sealed class CustomerCommandHandlers :
    IRequestHandler<CreateCustomerCommand, CreatedResponse>,
    IRequestHandler<UpdateCustomerCommand>,
    IRequestHandler<AddCustomerContactCommand, CreatedResponse>,
    IRequestHandler<SetCustomerActiveCommand>
{
    private readonly IApplicationDbContext _db;

    public CustomerCommandHandlers(IApplicationDbContext db) => _db = db;

    public async Task<CreatedResponse> Handle(CreateCustomerCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Customers.AnyAsync(c => c.Code == code, ct))
            throw new BusinessRuleException("Customer.DuplicateCode", $"Customer code {code} already exists.");

        var customer = Customer.Create(
            code, request.Name, request.Email, request.Phone, request.BillingAddress.ToDomain(),
            request.CreditLimit, request.PaymentTermsDays, request.TaxNumber);

        foreach (var c in request.Contacts ?? Array.Empty<ContactInput>())
            customer.AddContact(c.FullName, c.Email, c.Phone, c.JobTitle, c.IsPrimary);

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(customer.Id, customer.Code);
    }

    public async Task Handle(UpdateCustomerCommand request, CancellationToken ct)
    {
        var customer = await FindAsync(request.Id, ct);
        customer.UpdateDetails(request.Name, request.Email, request.Phone, request.BillingAddress.ToDomain());
        await _db.SaveChangesAsync(ct);
    }

    public async Task<CreatedResponse> Handle(AddCustomerContactCommand request, CancellationToken ct)
    {
        var customer = await FindAsync(request.CustomerId, ct);
        var c = request.Contact;
        var contact = customer.AddContact(c.FullName, c.Email, c.Phone, c.JobTitle, c.IsPrimary);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(contact.Id);
    }

    public async Task Handle(SetCustomerActiveCommand request, CancellationToken ct)
    {
        var customer = await FindAsync(request.Id, ct);
        if (request.IsActive) customer.Activate(); else customer.Deactivate();
        await _db.SaveChangesAsync(ct);
    }

    private async Task<Customer> FindAsync(Guid id, CancellationToken ct) =>
        await _db.Customers.Include(c => c.Contacts).FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new NotFoundException(nameof(Customer), id);
}
