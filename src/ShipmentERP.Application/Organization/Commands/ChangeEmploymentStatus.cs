using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Organization;

/// <summary>
/// Moves an employee to another employment status (leave, return, termination). A driver who leaves or is
/// terminated is taken off the available-drivers list so Operations cannot assign them.
/// </summary>
public sealed record ChangeEmploymentStatusCommand(Guid EmployeeId, EmploymentStatus Status) : IRequest;

internal sealed class ChangeEmploymentStatusValidator : AbstractValidator<ChangeEmploymentStatusCommand>
{
    public ChangeEmploymentStatusValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}

internal sealed class ChangeEmploymentStatusHandler : IRequestHandler<ChangeEmploymentStatusCommand>
{
    private readonly IApplicationDbContext _db;

    public ChangeEmploymentStatusHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(ChangeEmploymentStatusCommand request, CancellationToken ct)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == request.EmployeeId, ct)
            ?? throw NotFoundException.For<Employee>(request.EmployeeId);

        employee.ChangeStatus(request.Status);

        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.EmployeeId == employee.Id, ct);
        if (driver is not null && employee.Status != EmploymentStatus.Active)
            driver.MarkBusy();
        else if (driver is not null && !await _db.Shipments.AnyAsync(s => s.Assignments.Any(a => a.IsActive && a.DriverId == driver.Id) &&
                                                                          ShipmentMetrics.OpenStatuses.Contains(s.Status), ct))
            driver.MarkAvailable();

        await _db.SaveChangesAsync(ct);
    }
}
