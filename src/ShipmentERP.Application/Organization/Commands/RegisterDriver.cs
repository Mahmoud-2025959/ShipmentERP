using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Organization;

/// <summary>
/// Registers a driver: an existing employee (internal, name and contact come from the employee record) or a
/// driver of an approved carrier (external). Exactly one of <see cref="EmployeeId"/> / <see cref="CarrierVendorId"/> is given.
/// </summary>
public sealed record RegisterDriverCommand(
    Guid? EmployeeId, Guid? CarrierVendorId, string? ExternalName, string? ExternalPhone, string LicenseNumber, DateOnly LicenseExpiry)
    : IRequest<Guid>;

internal sealed class RegisterDriverValidator : AbstractValidator<RegisterDriverCommand>
{
    public RegisterDriverValidator()
    {
        RuleFor(x => x).Must(x => x.EmployeeId.HasValue ^ x.CarrierVendorId.HasValue).WithMessage(DriverTexts.EmployeeOrCarrier);
        RuleFor(x => x.ExternalName).NotEmpty().MaximumLength(DriverFields.ExternalName.MaxLength).When(x => x.CarrierVendorId.HasValue);
        RuleFor(x => x.ExternalPhone).MaximumLength(DriverFields.ExternalPhone.MaxLength);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(DriverFields.LicenseNumber.MaxLength);
    }
}

internal static class DriverTexts
{
    public const string EmployeeOrCarrier = "Give either an employee (internal driver) or a carrier (external driver).";
}

internal sealed class RegisterDriverHandler : IRequestHandler<RegisterDriverCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public RegisterDriverHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(RegisterDriverCommand request, CancellationToken ct)
    {
        Driver driver;
        if (request.EmployeeId is { } employeeId)
        {
            if (!await _db.Employees.AnyAsync(e => e.Id == employeeId, ct))
                throw NotFoundException.For<Employee>(employeeId);
            if (await _db.Drivers.AnyAsync(d => d.EmployeeId == employeeId, ct))
                throw new BusinessRuleException(OrganizationRules.AlreadyADriver);
            driver = Driver.CreateInternal(employeeId, request.LicenseNumber, request.LicenseExpiry);
        }
        else
        {
            var carrierId = request.CarrierVendorId!.Value;
            var carrier = await _db.Vendors.AsNoTracking().FirstOrDefaultAsync(v => v.Id == carrierId, ct)
                ?? throw NotFoundException.For<Vendor>(carrierId);
            if (!carrier.IsCarrier)
                throw new BusinessRuleException(DriverErrors.VendorNotACarrier);
            driver = Driver.CreateExternal(carrierId, request.ExternalName!, request.ExternalPhone, request.LicenseNumber, request.LicenseExpiry);
        }

        _db.Drivers.Add(driver);
        await _db.SaveChangesAsync(ct);
        return driver.Id;
    }
}
