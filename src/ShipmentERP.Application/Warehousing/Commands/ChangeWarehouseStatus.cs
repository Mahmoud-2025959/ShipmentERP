using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Warehousing;

/// <summary>An inactive warehouse accepts no goods and no shipment can leave from it; its history stays.</summary>
public sealed record ChangeWarehouseStatusCommand(Guid WarehouseId, bool IsActive) : IRequest;

internal sealed class ChangeWarehouseStatusHandler : IRequestHandler<ChangeWarehouseStatusCommand>
{
    private readonly IApplicationDbContext _db;

    public ChangeWarehouseStatusHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ChangeWarehouseStatusCommand request, CancellationToken ct)
    {
        var warehouse = await _db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.WarehouseId, ct)
            ?? throw NotFoundException.For<Warehouse>(request.WarehouseId);

        if (request.IsActive)
            warehouse.Activate();
        else
            warehouse.Deactivate();

        await _db.SaveChangesAsync(ct);
    }
}
