using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

/// <summary>Driving licence of a new hire who will also drive company trucks (the driver record is created with the employee).</summary>
public sealed record DriverLicenseInput(string LicenseNumber, DateOnly LicenseExpiry);

/// <summary>HR hires an employee into a department and position; drivers get their driver record at the same time.</summary>
public sealed record HireEmployeeCommand(
    string EmployeeNumber, string FirstName, string LastName, string Email, string? Phone, Guid DepartmentId, Guid JobPositionId,
    DateOnly HireDate, DriverLicenseInput? DriverLicense) : IRequest<Guid>;

internal sealed class HireEmployeeValidator : AbstractValidator<HireEmployeeCommand>
{
    public HireEmployeeValidator()
    {
        RuleFor(x => x.EmployeeNumber).NotEmpty().MaximumLength(EmployeeFields.EmployeeNumber.MaxLength);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(EmployeeFields.FirstName.MaxLength);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(EmployeeFields.LastName.MaxLength);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(EmployeeFields.Email.MaxLength);
        RuleFor(x => x.Phone).MaximumLength(EmployeeFields.Phone.MaxLength);
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.JobPositionId).NotEmpty();
        RuleFor(x => x.DriverLicense!.LicenseNumber).NotEmpty().MaximumLength(DriverFields.LicenseNumber.MaxLength)
            .When(x => x.DriverLicense is not null);
    }
}

internal sealed class HireEmployeeHandler : IRequestHandler<HireEmployeeCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public HireEmployeeHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(HireEmployeeCommand request, CancellationToken ct)
    {
        await _db.EnsurePlacementAsync(request.DepartmentId, request.JobPositionId, ct);

        var employee = Employee.Hire(
            request.EmployeeNumber, request.FirstName, request.LastName, request.Email, request.Phone,
            request.DepartmentId, request.JobPositionId, request.HireDate);

        if (await _db.Employees.AnyAsync(e => e.EmployeeNumber == employee.EmployeeNumber, ct))
            throw new BusinessRuleException(OrganizationRules.DuplicateEmployeeNumber(employee.EmployeeNumber));
        if (await _db.Employees.AnyAsync(e => e.Email == employee.Email, ct))
            throw new BusinessRuleException(OrganizationRules.DuplicateEmployeeEmail(employee.Email));

        _db.Employees.Add(employee);
        if (request.DriverLicense is { } license)
            _db.Drivers.Add(Driver.CreateInternal(employee.Id, license.LicenseNumber, license.LicenseExpiry));

        await _db.SaveChangesAsync(ct);
        return employee.Id;
    }
}
