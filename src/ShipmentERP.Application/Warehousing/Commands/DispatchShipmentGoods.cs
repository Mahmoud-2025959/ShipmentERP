using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Warehousing;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Warehousing;

public sealed record DispatchLine(Guid InventoryItemId, decimal Quantity);

/// <summary>
/// Step 10: the warehouse records the dispatch. Stock leaves the warehouse (one movement per line, linked to the
/// shipment) and the shipment moves to Dispatched in the same transaction, so stock and tracking never disagree.
/// </summary>
public sealed record DispatchShipmentGoodsCommand(Guid WarehouseId, Guid ShipmentId, IReadOnlyList<DispatchLine> Lines, string? Location)
    : IRequest;

internal sealed class DispatchShipmentGoodsValidator : AbstractValidator<DispatchShipmentGoodsCommand>
{
    public DispatchShipmentGoodsValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleFor(x => x.Lines)
            .Must(lines => lines.Select(l => l.InventoryItemId).Distinct().Count() == lines.Count)
            .WithMessage(DispatchTexts.DuplicateItems)
            .When(x => x.Lines is not null);
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.InventoryItemId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(decimal.Zero);
        });
    }
}

internal static class DispatchTexts
{
    public const string DuplicateItems = "Each inventory item may appear only once per dispatch.";
}

internal sealed class DispatchShipmentGoodsHandler : IRequestHandler<DispatchShipmentGoodsCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly IShipmentRepository _shipments;
    private readonly IWarehouseDirectory _warehouses;
    private readonly TimeProvider _timeProvider;

    public DispatchShipmentGoodsHandler(
        IApplicationDbContext db, IShipmentRepository shipments, IWarehouseDirectory warehouses, TimeProvider timeProvider)
    {
        _db = db;
        _shipments = shipments;
        _warehouses = warehouses;
        _timeProvider = timeProvider;
    }

    public async Task Handle(DispatchShipmentGoodsCommand request, CancellationToken ct)
    {
        if (!await _warehouses.IsActiveAsync(request.WarehouseId, ct))
            throw new BusinessRuleException(WarehouseErrors.Unavailable);

        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        shipment.AllocateWarehouse(request.WarehouseId);

        var ids = request.Lines.Select(l => l.InventoryItemId).ToArray();
        var items = await _db.InventoryItems.Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);

        var now = _timeProvider.UtcNow();
        foreach (var line in request.Lines)
        {
            var item = items.GetValueOrDefault(line.InventoryItemId) ?? throw NotFoundException.For<InventoryItem>(line.InventoryItemId);
            item.DispatchFor(shipment, line.Quantity, now);
        }

        shipment.Dispatch(request.Location, now);
        await _shipments.SaveChangesAsync(ct);
    }
}
