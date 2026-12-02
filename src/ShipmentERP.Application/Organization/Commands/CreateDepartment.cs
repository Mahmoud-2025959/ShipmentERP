using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

public sealed record CreateDepartmentCommand(string Code, string Name) : IRequest<Guid>;

internal sealed class CreateDepartmentValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(DepartmentFields.Code.MaxLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(DepartmentFields.Name.MaxLength);
    }
}

internal sealed class CreateDepartmentHandler : IRequestHandler<CreateDepartmentCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public CreateDepartmentHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateDepartmentCommand request, CancellationToken ct)
    {
        var companyId = await _db.Companies.OrderBy(c => c.CreatedAtUtc).Select(c => c.Id).FirstAsync(ct);
        var department = Department.Create(companyId, request.Code, request.Name);
        if (await _db.Departments.AnyAsync(d => d.Code == department.Code, ct))
            throw new BusinessRuleException(OrganizationRules.DuplicateDepartmentCode(department.Code));

        _db.Departments.Add(department);
        await _db.SaveChangesAsync(ct);
        return department.Id;
    }
}
