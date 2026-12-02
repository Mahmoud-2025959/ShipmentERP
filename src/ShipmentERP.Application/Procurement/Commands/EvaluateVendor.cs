using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Procurement;

/// <summary>Procurement scores a vendor, optionally for one purchase order (vendor evaluation / quality KPI).</summary>
public sealed record EvaluateVendorCommand(
    Guid VendorId, Guid? PurchaseOrderId, int OnTimeScore, int QualityScore, int CommunicationScore, string? Comment) : IRequest<Guid>;

internal sealed class EvaluateVendorValidator : AbstractValidator<EvaluateVendorCommand>
{
    public EvaluateVendorValidator()
    {
        RuleFor(x => x.VendorId).NotEmpty();
        RuleFor(x => x.OnTimeScore).InclusiveBetween(VendorEvaluation.MinScore, VendorEvaluation.MaxScore);
        RuleFor(x => x.QualityScore).InclusiveBetween(VendorEvaluation.MinScore, VendorEvaluation.MaxScore);
        RuleFor(x => x.CommunicationScore).InclusiveBetween(VendorEvaluation.MinScore, VendorEvaluation.MaxScore);
        RuleFor(x => x.Comment).MaximumLength(VendorEvaluationFields.Comment.MaxLength);
    }
}

internal sealed class EvaluateVendorHandler : IRequestHandler<EvaluateVendorCommand, Guid>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public EvaluateVendorHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(EvaluateVendorCommand request, CancellationToken ct)
    {
        if (!await _db.Vendors.AnyAsync(v => v.Id == request.VendorId, ct))
            throw NotFoundException.For<Vendor>(request.VendorId);

        PurchaseOrder? order = null;
        if (request.PurchaseOrderId is { } orderId)
        {
            order = await _db.PurchaseOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct)
                ?? throw NotFoundException.For<PurchaseOrder>(orderId);
            if (await _db.VendorEvaluations.AnyAsync(e => e.PurchaseOrderId == orderId, ct))
                throw new BusinessRuleException(VendorEvaluationErrors.AlreadyEvaluated);
        }

        var evaluation = VendorEvaluation.Record(
            request.VendorId, order, _timeProvider.UtcToday(), request.OnTimeScore, request.QualityScore, request.CommunicationScore, request.Comment);

        _db.VendorEvaluations.Add(evaluation);
        await _db.SaveChangesAsync(ct);
        return evaluation.Id;
    }
}
