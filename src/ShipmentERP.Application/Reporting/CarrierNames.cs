using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Reporting;

internal static class CarrierNames
{
    /// <summary>Names of the given carriers; a null id is the company's own fleet.</summary>
    public static async Task<Func<Guid?, string>> CarrierNameResolverAsync(
        this IApplicationDbContext db, IEnumerable<Guid?> carrierIds, CancellationToken ct)
    {
        var ids = carrierIds.Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToArray();
        var names = await db.Vendors.AsNoTracking().Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Name, ct);

        return id => id is null ? ReportingTexts.OwnFleet : names.GetValueOrDefault(id.Value, DisplayText.Unknown);
    }
}
