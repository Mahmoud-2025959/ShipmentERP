using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;

namespace ShipmentERP.Application.Shipments;

/// <summary>Makes a driver available again when a shipment no longer needs them.</summary>
public interface IDriverAvailability
{
    /// <summary>Marks the driver available. Does nothing when <paramref name="driverId"/> is null.</summary>
    Task ReleaseAsync(Guid? driverId, CancellationToken cancellationToken);
}

internal sealed class DriverAvailability : IDriverAvailability
{
    private readonly IApplicationDbContext _db;

    public DriverAvailability(IApplicationDbContext db) => _db = db;

    public async Task ReleaseAsync(Guid? driverId, CancellationToken cancellationToken)
    {
        if (driverId is null) return;

        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == driverId, cancellationToken);
        driver?.MarkAvailable();
    }
}
