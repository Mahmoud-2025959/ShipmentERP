using FluentValidation;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Application.Reporting;

/// <summary>
/// Filters shared by every dashboard, drill-down and export. The period is a business date: planned pick-up for
/// shipments, invoice date for invoices, incurred date for expenses. <see cref="DepartmentId"/> scopes the approval overview.
/// </summary>
public sealed record DashboardFilter(
    DateOnly? From = null, DateOnly? To = null, Guid? DepartmentId = null, Guid? CustomerId = null, Guid? VendorId = null,
    ShipmentStatus? Status = null, string? Destination = null)
{
    public static readonly DashboardFilter None = new();

    /// <summary>True when financial figures must be limited to the shipments matching the filter.</summary>
    public bool HasShipmentDimensions =>
        CustomerId.HasValue || VendorId.HasValue || Status.HasValue || !string.IsNullOrWhiteSpace(Destination);

    /// <summary>Start of the period as a UTC timestamp (inclusive), for audit timestamps such as approval decisions.</summary>
    public DateTime? FromUtc => From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    /// <summary>End of the period as a UTC timestamp (exclusive).</summary>
    public DateTime? ToUtcExclusive => To?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}

internal sealed class DashboardFilterValidator : AbstractValidator<DashboardFilter>
{
    public DashboardFilterValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From.HasValue && x.To.HasValue);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.Destination).MaximumLength(AddressFields.City.MaxLength);
    }
}
