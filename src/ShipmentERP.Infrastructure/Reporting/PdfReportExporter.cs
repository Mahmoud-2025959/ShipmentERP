using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ShipmentERP.Application.Reporting;

namespace ShipmentERP.Infrastructure.Reporting;

/// <summary>PDF export (QuestPDF): title, filters, then every table, with page numbers.</summary>
internal sealed class PdfReportExporter : IReportExporter
{
    private const float PageMargin = 30;
    private const float BodyFontSize = 9;
    private const float TitleFontSize = 16;
    private const float SectionFontSize = 12;
    private const float SectionSpacing = 14;
    private const float CellPadding = 3;
    private const float RowBorder = 0.5f;
    private const string GeneratedLabel = "Generated (UTC): ";
    private const string FilterSeparator = ": ";
    private const string PageSeparator = " / ";

    public ReportFormat Format => ReportFormat.Pdf;

    public string ContentType => "application/pdf";

    public string FileExtension => ".pdf";

    public byte[] Render(ReportDocument document) =>
        Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(PageMargin);
            page.DefaultTextStyle(style => style.FontSize(BodyFontSize));

            page.Header().Column(header =>
            {
                header.Item().Text(document.Title).FontSize(TitleFontSize).Bold();
                header.Item().Text(GeneratedLabel + ReportValueFormatter.Format(document.GeneratedAtUtc));
                foreach (var filter in document.Filters)
                    header.Item().Text(filter.Name + FilterSeparator + filter.Value);
            });

            page.Content().Column(content =>
            {
                foreach (var table in document.Tables)
                {
                    content.Item().PaddingTop(SectionSpacing).Text(table.Title).FontSize(SectionFontSize).SemiBold();
                    content.Item().Table(grid => WriteTable(grid, table));
                }
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.CurrentPageNumber();
                text.Span(PageSeparator);
                text.TotalPages();
            });
        })).GeneratePdf();

    private static void WriteTable(TableDescriptor grid, ReportTable table)
    {
        grid.ColumnsDefinition(columns =>
        {
            foreach (var _ in table.Columns)
                columns.RelativeColumn();
        });

        grid.Header(header =>
        {
            foreach (var column in table.Columns)
                header.Cell().Background(Colors.Grey.Lighten3).Padding(CellPadding).Text(column).SemiBold();
        });

        foreach (var row in table.Rows)
        foreach (var value in row)
            grid.Cell().BorderBottom(RowBorder).BorderColor(Colors.Grey.Lighten2).Padding(CellPadding).Text(ReportValueFormatter.Format(value));
    }
}
