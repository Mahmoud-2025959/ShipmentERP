using FluentValidation;
using MediatR;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Warehousing;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Damaged or missing goods are written off with a reason; the movement is audited and visible to management.</summary>
public sealed record ReportGoodsLossCommand(Guid InventoryItemId, InventoryMovementType Type, decimal Quantity, string Reason) : IRequest;

internal sealed class ReportGoodsLossValidator : AbstractValidator<ReportGoodsLossCommand>
{
    public ReportGoodsLossValidator()
    {
        RuleFor(x => x.InventoryItemId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Quantity).GreaterThan(decimal.Zero);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(InventoryMovementFields.Reason.MaxLength);
    }
}

internal sealed class ReportGoodsLossHandler : IRequestHandler<ReportGoodsLossCommand>
{
    private readonly IInventoryItemRepository _items;
    private readonly TimeProvider _timeProvider;

    public ReportGoodsLossHandler(IInventoryItemRepository items, TimeProvider timeProvider)
    {
        _items = items;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ReportGoodsLossCommand request, CancellationToken ct)
    {
        var item = await _items.GetForUpdateAsync(request.InventoryItemId, ct);
        item.ReportLoss(request.Type, request.Quantity, request.Reason, _timeProvider.UtcNow());
        await _items.SaveChangesAsync(ct);
    }
}
