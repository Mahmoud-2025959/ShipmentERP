using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Warehousing;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Incoming goods: a customer's stock is received into a warehouse (the item is registered on first receipt).</summary>
public sealed record ReceiveGoodsCommand(
    Guid WarehouseId, Guid CustomerId, string Sku, string Description, decimal VolumePerUnitCbm, decimal Quantity, string? Reference)
    : IRequest<Guid>;

internal sealed class ReceiveGoodsValidator : AbstractValidator<ReceiveGoodsCommand>
{
    public ReceiveGoodsValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(InventoryItemFields.Sku.MaxLength);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(InventoryItemFields.Description.MaxLength);
        RuleFor(x => x.VolumePerUnitCbm).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(x => x.Quantity).GreaterThan(decimal.Zero);
        RuleFor(x => x.Reference).MaximumLength(InventoryMovementFields.Reference.MaxLength);
    }
}

internal sealed class ReceiveGoodsHandler : IRequestHandler<ReceiveGoodsCommand, Guid>
{
    private readonly IApplicationDbContext _db;
    private readonly IWarehouseCapacity _capacity;
    private readonly TimeProvider _timeProvider;

    public ReceiveGoodsHandler(IApplicationDbContext db, IWarehouseCapacity capacity, TimeProvider timeProvider)
    {
        _db = db;
        _capacity = capacity;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(ReceiveGoodsCommand request, CancellationToken ct)
    {
        var warehouse = await _db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.WarehouseId, ct)
            ?? throw NotFoundException.For<Warehouse>(request.WarehouseId);
        if (!await _db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
            throw NotFoundException.For<Customer>(request.CustomerId);

        var sku = InventoryItem.NormalizeSku(request.Sku);
        var item = await _db.InventoryItems.FirstOrDefaultAsync(
            i => i.WarehouseId == warehouse.Id && i.CustomerId == request.CustomerId && i.Sku == sku, ct);
        if (item is null)
        {
            item = InventoryItem.Register(warehouse.Id, request.CustomerId, sku, request.Description, request.VolumePerUnitCbm);
            _db.InventoryItems.Add(item);
        }

        var usedCbm = await _capacity.UsedVolumeAsync(warehouse.Id, ct);
        warehouse.EnsureCanStore(usedCbm, request.Quantity * item.VolumePerUnitCbm);

        item.Receive(request.Quantity, request.Reference, _timeProvider.UtcNow());
        await _db.SaveChangesAsync(ct);
        return item.Id;
    }
}
