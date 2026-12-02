using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Reporting;

/// <summary>Prints the filters a report was produced with, using names instead of identifiers.</summary>
public interface IReportFilterDescriber
{
    Task<IReadOnlyList<ReportFilterLine>> DescribeAsync(DashboardFilter filter, CancellationToken cancellationToken);
}

internal sealed class ReportFilterDescriber : IReportFilterDescriber
{
    private const string DateFormat = "yyyy-MM-dd";

    private readonly IApplicationDbContext _db;

    public ReportFilterDescriber(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ReportFilterLine>> DescribeAsync(DashboardFilter filter, CancellationToken ct)
    {
        var lines = new List<ReportFilterLine>();

        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                lines.Add(new ReportFilterLine(ReportTables.Humanize(name), value));
        }

        Add(nameof(filter.From), filter.From?.ToString(DateFormat, CultureInfo.InvariantCulture));
        Add(nameof(filter.To), filter.To?.ToString(DateFormat, CultureInfo.InvariantCulture));
        if (filter.DepartmentId is { } departmentId)
            Add(nameof(filter.DepartmentId), await NameOrUnknown(_db.Departments.Where(d => d.Id == departmentId).Select(d => d.Name), ct));
        if (filter.CustomerId is { } customerId)
            Add(nameof(filter.CustomerId), await NameOrUnknown(_db.Customers.Where(c => c.Id == customerId).Select(c => c.Name), ct));
        if (filter.VendorId is { } vendorId)
            Add(nameof(filter.VendorId), await NameOrUnknown(_db.Vendors.Where(v => v.Id == vendorId).Select(v => v.Name), ct));
        Add(nameof(filter.Status), filter.Status?.ToString());
        Add(nameof(filter.Destination), filter.Destination);

        return lines;
    }

    private static async Task<string> NameOrUnknown(IQueryable<string> name, CancellationToken ct) =>
        await name.FirstOrDefaultAsync(ct) ?? DisplayText.Unknown;
}
