using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

/// <summary>Vendor Management records a framework contract with its agreed route rates.</summary>
public sealed record SignVendorContractCommand(
    Guid VendorId, string Number, DateOnly StartDate, DateOnly EndDate, int PaymentTermsDays, string Currency,
    IReadOnlyList<VendorServiceRateInput> Rates) : IRequest<Guid>;

internal sealed class VendorServiceRateInputValidator : AbstractValidator<VendorServiceRateInput>
{
    public VendorServiceRateInputValidator()
    {
        RuleFor(x => x.OriginCity).NotEmpty().MaximumLength(VendorServiceRateFields.OriginCity.MaxLength);
        RuleFor(x => x.DestinationCity).NotEmpty().MaximumLength(VendorServiceRateFields.DestinationCity.MaxLength);
        RuleFor(x => x.RatePerKg).GreaterThan(decimal.Zero);
        RuleFor(x => x.MinimumCharge).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(x => x.TransitDays).GreaterThan(default(int));
    }
}

internal sealed class SignVendorContractValidator : AbstractValidator<SignVendorContractCommand>
{
    public SignVendorContractValidator()
    {
        RuleFor(x => x.VendorId).NotEmpty();
        RuleFor(x => x.Number).NotEmpty().MaximumLength(VendorContractFields.Number.MaxLength);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.PaymentTermsDays).InclusiveBetween(VendorContract.MinPaymentTermsDays, VendorContract.MaxPaymentTermsDays);
        RuleFor(x => x.Currency).NotEmpty().Length(VendorContractFields.Currency.MaxLength);
        RuleFor(x => x.Rates).NotNull();
        RuleForEach(x => x.Rates).SetValidator(new VendorServiceRateInputValidator());
    }
}

internal sealed class SignVendorContractHandler : IRequestHandler<SignVendorContractCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public SignVendorContractHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(SignVendorContractCommand request, CancellationToken ct)
    {
        var vendor = await _db.Vendors.AsNoTracking().FirstOrDefaultAsync(v => v.Id == request.VendorId, ct)
            ?? throw NotFoundException.For<Vendor>(request.VendorId);

        var contract = VendorContract.Sign(request.Number, vendor, request.StartDate, request.EndDate, request.PaymentTermsDays, request.Currency);
        if (await _db.VendorContracts.AnyAsync(c => c.Number == contract.Number, ct))
            throw new BusinessRuleException(VendorContractErrors.DuplicateNumber(contract.Number));

        foreach (var rate in request.Rates)
            contract.AddRate(rate.OriginCity, rate.DestinationCity, rate.RatePerKg, rate.MinimumCharge, rate.TransitDays);

        _db.VendorContracts.Add(contract);
        await _db.SaveChangesAsync(ct);
        return contract.Id;
    }
}
