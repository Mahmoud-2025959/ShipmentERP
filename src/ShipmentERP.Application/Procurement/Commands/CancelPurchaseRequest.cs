using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Procurement;

public sealed record CancelPurchaseRequestCommand(Guid PurchaseRequestId, string Reason) : IRequest;

internal sealed class CancelPurchaseRequestValidator : AbstractValidator<CancelPurchaseRequestCommand>
{
    public CancelPurchaseRequestValidator() =>
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(PurchaseRequestFields.CancellationReason.MaxLength);
}

internal sealed class CancelPurchaseRequestHandler : IRequestHandler<CancelPurchaseRequestCommand>
{
    private readonly IPurchaseRequestRepository _requests;

    public CancelPurchaseRequestHandler(IPurchaseRequestRepository requests) => _requests = requests;

    public async Task Handle(CancelPurchaseRequestCommand request, CancellationToken ct)
    {
        var purchaseRequest = await _requests.GetForUpdateAsync(request.PurchaseRequestId, ct);
        purchaseRequest.Cancel(request.Reason);
        await _requests.SaveChangesAsync(ct);
    }
}
