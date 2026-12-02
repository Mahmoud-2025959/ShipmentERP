namespace ShipmentERP.Application.Reporting;

public enum ReportFormat
{
    Excel = 1,
    Pdf = 2
}

public enum DashboardKind
{
    Executive = 1,
    Operations = 2,
    Finance = 3,
    Vendors = 4
}

/// <summary>A format-neutral table. Values keep their type (numbers stay numbers in Excel).</summary>
public sealed record ReportTable(string Title, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<object?>> Rows);

public sealed record ReportFilterLine(string Name, string Value);

/// <summary>What a report contains, independent of how it is rendered (Excel, PDF, …).</summary>
public sealed record ReportDocument(
    string Title, DateTime GeneratedAtUtc, IReadOnlyList<ReportFilterLine> Filters, IReadOnlyList<ReportTable> Tables);

public sealed record ExportedFile(string FileName, string ContentType, byte[] Content);

/// <summary>Renders a report in one file format. A new format is a new implementation; nothing else changes.</summary>
public interface IReportExporter
{
    ReportFormat Format { get; }

    string ContentType { get; }

    string FileExtension { get; }

    byte[] Render(ReportDocument document);
}

/// <summary>Builds the report of one dashboard from the same query the dashboard uses.</summary>
public interface IDashboardReportBuilder
{
    DashboardKind Kind { get; }

    Task<ReportDocument> BuildAsync(DashboardFilter filter, CancellationToken cancellationToken);
}
