using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

public sealed record RenewDriverLicenseCommand(Guid DriverId, string LicenseNumber, DateOnly LicenseExpiry) : IRequest;

internal sealed class RenewDriverLicenseValidator : AbstractValidator<RenewDriverLicenseCommand>
{
    public RenewDriverLicenseValidator()
    {
        RuleFor(x => x.DriverId).NotEmpty();
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(DriverFields.LicenseNumber.MaxLength);
    }
}

internal sealed class RenewDriverLicenseHandler : IRequestHandler<RenewDriverLicenseCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public RenewDriverLicenseHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task Handle(RenewDriverLicenseCommand request, CancellationToken ct)
    {
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, ct)
            ?? throw NotFoundException.For<Driver>(request.DriverId);

        driver.RenewLicense(request.LicenseNumber, request.LicenseExpiry, _timeProvider.UtcToday());
        await _db.SaveChangesAsync(ct);
    }
}
