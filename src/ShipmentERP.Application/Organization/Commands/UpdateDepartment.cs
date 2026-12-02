using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

/// <summary>Renames a department and/or (de)activates it. An inactive department keeps its history.</summary>
public sealed record UpdateDepartmentCommand(Guid DepartmentId, string Name, bool IsActive) : IRequest;

internal sealed class UpdateDepartmentValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(DepartmentFields.Name.MaxLength);
    }
}

internal sealed class UpdateDepartmentHandler : IRequestHandler<UpdateDepartmentCommand>
{
    private readonly IApplicationDbContext _db;

    public UpdateDepartmentHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(UpdateDepartmentCommand request, CancellationToken ct)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct)
            ?? throw NotFoundException.For<Department>(request.DepartmentId);

        department.Rename(request.Name);
        if (request.IsActive)
            department.Activate();
        else
            department.Deactivate();

        await _db.SaveChangesAsync(ct);
    }
}
