using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record RegisterVendorCommand(
    string Code, string Name, VendorType Type, string Email, string? Phone, string? TaxNumber, AddressDto Address) : IRequest<CreatedResponse>;

internal sealed class RegisterVendorValidator : AbstractValidator<RegisterVendorCommand>
{
    public RegisterVendorValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(VendorFields.Code.MaxLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(VendorFields.Name.MaxLength);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressValidator());
    }
}

internal sealed class RegisterVendorHandler : IRequestHandler<RegisterVendorCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;

    public RegisterVendorHandler(IApplicationDbContext db) => _db = db;

    public async Task<CreatedResponse> Handle(RegisterVendorCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Vendors.AnyAsync(v => v.Code == code, ct))
            throw new BusinessRuleException(VendorErrors.DuplicateCode(code));

        var vendor = Vendor.Register(code, request.Name, request.Type, request.Email, request.Phone, request.Address.ToDomain(), request.TaxNumber);
        _db.Vendors.Add(vendor);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(vendor.Id, vendor.Code);
    }
}
