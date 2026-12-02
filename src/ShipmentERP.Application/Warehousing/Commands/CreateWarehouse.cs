using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Registers a storage location; rented warehouses reference their warehouse-provider vendor.</summary>
public sealed record CreateWarehouseCommand(string Code, string Name, AddressDto Address, decimal CapacityCbm, Guid? ProviderVendorId)
    : IRequest<Guid>;

internal sealed class CreateWarehouseValidator : AbstractValidator<CreateWarehouseCommand>
{
    public CreateWarehouseValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(WarehouseFields.Code.MaxLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(WarehouseFields.Name.MaxLength);
        RuleFor(x => x.Address).NotNull();
        RuleFor(x => x.CapacityCbm).GreaterThan(decimal.Zero);
    }
}

internal sealed class CreateWarehouseHandler : IRequestHandler<CreateWarehouseCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public CreateWarehouseHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateWarehouseCommand request, CancellationToken ct)
    {
        var code = Warehouse.NormalizeCode(request.Code);
        if (await _db.Warehouses.AnyAsync(w => w.Code == code, ct))
            throw new BusinessRuleException(WarehouseErrors.DuplicateCode(code));

        if (request.ProviderVendorId is { } vendorId)
        {
            // Vendor master data is owned by Vendor Management: only an approved warehouse provider can be referenced.
            var vendor = await _db.Vendors.FirstOrDefaultAsync(v => v.Id == vendorId, ct)
                ?? throw NotFoundException.For<Vendor>(vendorId);
            vendor.EnsureCanReceiveOrders();
        }

        var a = request.Address;
        var warehouse = Warehouse.Create(
            code, request.Name, Address.Create(a.Line1, a.City, a.Country, a.PostalCode), request.CapacityCbm, request.ProviderVendorId);

        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync(ct);
        return warehouse.Id;
    }
}
