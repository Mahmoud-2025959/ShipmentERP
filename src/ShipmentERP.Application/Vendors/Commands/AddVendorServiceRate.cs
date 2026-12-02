using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record AddVendorServiceRateCommand(Guid ContractId, VendorServiceRateInput Rate) : IRequest<Guid>;

internal sealed class AddVendorServiceRateValidator : AbstractValidator<AddVendorServiceRateCommand>
{
    public AddVendorServiceRateValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.Rate).NotNull().SetValidator(new VendorServiceRateInputValidator());
    }
}

internal sealed class AddVendorServiceRateHandler : IRequestHandler<AddVendorServiceRateCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public AddVendorServiceRateHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(AddVendorServiceRateCommand request, CancellationToken ct)
    {
        var contract = await _db.VendorContracts.Include(c => c.Rates).FirstOrDefaultAsync(c => c.Id == request.ContractId, ct)
            ?? throw NotFoundException.For<VendorContract>(request.ContractId);

        var r = request.Rate;
        var rate = contract.AddRate(r.OriginCity, r.DestinationCity, r.RatePerKg, r.MinimumCharge, r.TransitDays);
        await _db.SaveChangesAsync(ct);
        return rate.Id;
    }
}
