using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record TerminateVendorContractCommand(Guid ContractId, string Reason) : IRequest;

internal sealed class TerminateVendorContractValidator : AbstractValidator<TerminateVendorContractCommand>
{
    public TerminateVendorContractValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(VendorContractFields.TerminationReason.MaxLength);
    }
}

internal sealed class TerminateVendorContractHandler : IRequestHandler<TerminateVendorContractCommand>
{
    private readonly IApplicationDbContext _db;

    public TerminateVendorContractHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(TerminateVendorContractCommand request, CancellationToken ct)
    {
        var contract = await _db.VendorContracts.FirstOrDefaultAsync(c => c.Id == request.ContractId, ct)
            ?? throw NotFoundException.For<VendorContract>(request.ContractId);

        contract.Terminate(request.Reason);
        await _db.SaveChangesAsync(ct);
    }
}
