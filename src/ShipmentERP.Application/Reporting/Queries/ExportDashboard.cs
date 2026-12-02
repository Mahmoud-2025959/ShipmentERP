using System.Globalization;
using FluentValidation;
using MediatR;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Common;

namespace ShipmentERP.Application.Reporting;

/// <summary>Exports a dashboard to Excel or PDF with the same figures the screen shows.</summary>
public sealed record ExportDashboardQuery(DashboardKind Kind, ReportFormat Format, DashboardFilter Filter) : IRequest<ExportedFile>;

internal sealed class ExportDashboardValidator : AbstractValidator<ExportDashboardQuery>
{
    public ExportDashboardValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.Filter).NotNull().SetValidator(new DashboardFilterValidator());
    }
}

public static class ReportingErrors
{
    private const string Area = "Reporting";

    public static Error UnsupportedFormat(ReportFormat format) =>
        Error.For(Area, nameof(UnsupportedFormat), $"Export to {format} is not available.");

    public static Error UnsupportedDashboard(DashboardKind kind) =>
        Error.For(Area, nameof(UnsupportedDashboard), $"The {kind} dashboard cannot be exported.");
}

internal sealed class ExportDashboardHandler : IRequestHandler<ExportDashboardQuery, ExportedFile>
{
    private const string FileNameSeparator = "-";
    private const string TimestampFormat = "yyyyMMdd-HHmm";

    private readonly IEnumerable<IDashboardReportBuilder> _builders;
    private readonly IEnumerable<IReportExporter> _exporters;
    private readonly TimeProvider _timeProvider;

    public ExportDashboardHandler(IEnumerable<IDashboardReportBuilder> builders, IEnumerable<IReportExporter> exporters, TimeProvider timeProvider)
    {
        _builders = builders;
        _exporters = exporters;
        _timeProvider = timeProvider;
    }

    public async Task<ExportedFile> Handle(ExportDashboardQuery request, CancellationToken ct)
    {
        var builder = _builders.FirstOrDefault(b => b.Kind == request.Kind)
            ?? throw new BusinessRuleException(ReportingErrors.UnsupportedDashboard(request.Kind));
        var exporter = _exporters.FirstOrDefault(e => e.Format == request.Format)
            ?? throw new BusinessRuleException(ReportingErrors.UnsupportedFormat(request.Format));

        var document = await builder.BuildAsync(request.Filter, ct);
        var fileName = string.Join(FileNameSeparator,
            request.Kind.ToString().ToLowerInvariant(), ReportingTexts.DashboardSuffix,
            _timeProvider.UtcNow().ToString(TimestampFormat, CultureInfo.InvariantCulture)) + exporter.FileExtension;

        return new ExportedFile(fileName, exporter.ContentType, exporter.Render(document));
    }
}
