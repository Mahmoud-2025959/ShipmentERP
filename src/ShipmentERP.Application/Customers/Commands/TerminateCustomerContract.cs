using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Customers;

namespace ShipmentERP.Application.Customers;

public sealed record TerminateCustomerContractCommand(Guid ContractId, string Reason) : IRequest;

internal sealed class TerminateCustomerContractValidator : AbstractValidator<TerminateCustomerContractCommand>
{
    public TerminateCustomerContractValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(CustomerContractFields.TerminationReason.MaxLength);
    }
}

internal sealed class TerminateCustomerContractHandler : IRequestHandler<TerminateCustomerContractCommand>
{
    private readonly IApplicationDbContext _db;

    public TerminateCustomerContractHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(TerminateCustomerContractCommand request, CancellationToken ct)
    {
        var contract = await _db.CustomerContracts.FirstOrDefaultAsync(c => c.Id == request.ContractId, ct)
            ?? throw NotFoundException.For<CustomerContract>(request.ContractId);

        contract.Terminate(request.Reason);
        await _db.SaveChangesAsync(ct);
    }
}
