using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Application.Common.Validation;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Shipments;

public sealed record ReportShipmentDelayCommand(Guid ShipmentId, string Reason, string? Location, DateOnly? NewPlannedDeliveryDate) : IRequest;

internal sealed class ReportDelayValidator : AbstractValidator<ReportShipmentDelayCommand>
{
    public ReportDelayValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(ShipmentFields.DelayReason.MaxLength);
}

internal sealed class ReportShipmentDelayHandler : IRequestHandler<ReportShipmentDelayCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly TimeProvider _timeProvider;

    public ReportShipmentDelayHandler(IShipmentRepository shipments, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ReportShipmentDelayCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        shipment.ReportDelay(request.Reason, request.Location, request.NewPlannedDeliveryDate, _timeProvider.UtcNow());
        await _shipments.SaveChangesAsync(ct);
    }
}
