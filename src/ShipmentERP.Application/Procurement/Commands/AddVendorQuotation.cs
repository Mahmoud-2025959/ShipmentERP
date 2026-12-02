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

/// <summary>Procurement records a carrier's price offer for a purchase request.</summary>
public sealed record AddVendorQuotationCommand(
    Guid PurchaseRequestId, Guid VendorId, decimal Amount, string Currency, int TransitDays, DateOnly ValidUntil, string? Notes)
    : IRequest<Guid>;

internal sealed class AddVendorQuotationValidator : AbstractValidator<AddVendorQuotationCommand>
{
    public AddVendorQuotationValidator()
    {
        RuleFor(x => x.PurchaseRequestId).NotEmpty();
        RuleFor(x => x.VendorId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(decimal.Zero);
        RuleFor(x => x.Currency).NotEmpty().Length(VendorQuotationFields.Currency.MaxLength);
        RuleFor(x => x.TransitDays).GreaterThan(default(int));
        RuleFor(x => x.Notes).MaximumLength(VendorQuotationFields.Notes.MaxLength);
    }
}

internal sealed class AddVendorQuotationHandler : IRequestHandler<AddVendorQuotationCommand, Guid>
{
    private readonly IApplicationDbContext _db;
    private readonly IPurchaseRequestRepository _requests;
    private readonly TimeProvider _timeProvider;

    public AddVendorQuotationHandler(IApplicationDbContext db, IPurchaseRequestRepository requests, TimeProvider timeProvider)
    {
        _db = db;
        _requests = requests;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(AddVendorQuotationCommand request, CancellationToken ct)
    {
        var purchaseRequest = await _requests.GetForUpdateAsync(request.PurchaseRequestId, ct);

        // Only approved carriers may quote: vendor master data is owned by Vendor Management.
        var vendor = await _db.Vendors.FirstOrDefaultAsync(v => v.Id == request.VendorId, ct)
            ?? throw NotFoundException.For<Vendor>(request.VendorId);
        if (!vendor.IsCarrier)
            throw new BusinessRuleException(PurchaseRequestErrors.VendorNotACarrier(vendor.Code));
        vendor.EnsureCanReceiveOrders();

        var quotation = purchaseRequest.AddQuotation(
            vendor.Id, request.Amount, request.Currency, request.TransitDays, request.ValidUntil, request.Notes, _timeProvider.UtcToday());

        await _requests.SaveChangesAsync(ct);
        return quotation.Id;
    }
}
