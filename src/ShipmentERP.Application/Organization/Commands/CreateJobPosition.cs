using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

public sealed record CreateJobPositionCommand(Guid DepartmentId, string Title) : IRequest<Guid>;

internal sealed class CreateJobPositionValidator : AbstractValidator<CreateJobPositionCommand>
{
    public CreateJobPositionValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(JobPositionFields.Title.MaxLength);
    }
}

internal sealed class CreateJobPositionHandler : IRequestHandler<CreateJobPositionCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public CreateJobPositionHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateJobPositionCommand request, CancellationToken ct)
    {
        if (!await _db.Departments.AnyAsync(d => d.Id == request.DepartmentId, ct))
            throw NotFoundException.For<Department>(request.DepartmentId);

        var position = JobPosition.Create(request.DepartmentId, request.Title);
        _db.JobPositions.Add(position);
        await _db.SaveChangesAsync(ct);
        return position.Id;
    }
}
