using ClosedXML.Excel;
using ShipmentERP.Application.Reporting;

namespace ShipmentERP.Infrastructure.Reporting;

/// <summary>Excel export (ClosedXML): a summary sheet with the filters, then one sheet per table with typed cells.</summary>
internal sealed class ExcelReportExporter : IReportExporter
{
    private const int MaxSheetNameLength = 31;
    private const int HeaderRow = 1;
    private const int FirstColumn = 1;
    private const string SummarySheet = "Summary";
    private const string GeneratedLabel = "Generated (UTC)";
    private const string DateTimeFormat = "yyyy-mm-dd hh:mm";
    private const string DateFormat = "yyyy-mm-dd";
    private const string NumberFormat = "#,##0.00##";
    private const char SheetSuffixSeparator = ' ';

    public ReportFormat Format => ReportFormat.Excel;

    public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public string FileExtension => ".xlsx";

    public byte[] Render(ReportDocument document)
    {
        using var workbook = new XLWorkbook();
        WriteSummary(workbook.Worksheets.Add(SummarySheet), document);

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { SummarySheet };
        foreach (var table in document.Tables)
            WriteTable(workbook.Worksheets.Add(UniqueSheetName(table.Title, usedNames)), table);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteSummary(IXLWorksheet sheet, ReportDocument document)
    {
        var row = HeaderRow;
        sheet.Cell(row, FirstColumn).Value = document.Title;
        sheet.Cell(row, FirstColumn).Style.Font.Bold = true;

        row++;
        sheet.Cell(row, FirstColumn).Value = GeneratedLabel;
        WriteValue(sheet.Cell(row, FirstColumn + 1), document.GeneratedAtUtc);

        foreach (var filter in document.Filters)
        {
            row++;
            sheet.Cell(row, FirstColumn).Value = filter.Name;
            sheet.Cell(row, FirstColumn + 1).Value = filter.Value;
        }

        sheet.Columns().AdjustToContents();
    }

    private static void WriteTable(IXLWorksheet sheet, ReportTable table)
    {
        for (var c = 0; c < table.Columns.Count; c++)
            sheet.Cell(HeaderRow, FirstColumn + c).Value = table.Columns[c];
        sheet.Row(HeaderRow).Style.Font.Bold = true;

        for (var r = 0; r < table.Rows.Count; r++)
        for (var c = 0; c < table.Rows[r].Count; c++)
            WriteValue(sheet.Cell(HeaderRow + 1 + r, FirstColumn + c), table.Rows[r][c]);

        sheet.SheetView.FreezeRows(HeaderRow);
        sheet.Columns().AdjustToContents();
    }

    private static void WriteValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                return;
            case decimal number:
                cell.Value = number;
                cell.Style.NumberFormat.Format = NumberFormat;
                return;
            case int number:
                cell.Value = number;
                return;
            case double number:
                cell.Value = number;
                return;
            case bool flag:
                cell.Value = flag;
                return;
            case DateTime timestamp:
                cell.Value = timestamp;
                cell.Style.DateFormat.Format = DateTimeFormat;
                return;
            case DateOnly date:
                cell.Value = date.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = DateFormat;
                return;
            default:
                cell.Value = value.ToString();
                return;
        }
    }

    private static string UniqueSheetName(string title, ISet<string> usedNames)
    {
        var name = title.Length > MaxSheetNameLength ? title[..MaxSheetNameLength] : title;
        var candidate = name;
        for (var suffix = 2; !usedNames.Add(candidate); suffix++)
        {
            var tail = SheetSuffixSeparator + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);
            candidate = (name.Length + tail.Length > MaxSheetNameLength ? name[..(MaxSheetNameLength - tail.Length)] : name) + tail;
        }

        return candidate;
    }
}
