using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

public sealed record TransferEmployeeCommand(Guid EmployeeId, Guid DepartmentId, Guid JobPositionId) : IRequest;

internal sealed class TransferEmployeeValidator : AbstractValidator<TransferEmployeeCommand>
{
    public TransferEmployeeValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.JobPositionId).NotEmpty();
    }
}

internal sealed class TransferEmployeeHandler : IRequestHandler<TransferEmployeeCommand>
{
    private readonly IApplicationDbContext _db;

    public TransferEmployeeHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(TransferEmployeeCommand request, CancellationToken ct)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == request.EmployeeId, ct)
            ?? throw NotFoundException.For<Employee>(request.EmployeeId);
        await _db.EnsurePlacementAsync(request.DepartmentId, request.JobPositionId, ct);

        employee.Transfer(request.DepartmentId, request.JobPositionId);
        await _db.SaveChangesAsync(ct);
    }
}
