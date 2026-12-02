using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record BlockVendorCommand(Guid Id, string Reason) : IRequest;

internal sealed class BlockVendorValidator : AbstractValidator<BlockVendorCommand>
{
    public BlockVendorValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(VendorFields.BlockReason.MaxLength);
}

internal sealed class BlockVendorHandler : IRequestHandler<BlockVendorCommand>
{
    private readonly IVendorRepository _vendors;

    public BlockVendorHandler(IVendorRepository vendors) => _vendors = vendors;

    public async Task Handle(BlockVendorCommand request, CancellationToken ct)
    {
        var vendor = await _vendors.GetForUpdateAsync(request.Id, ct);
        vendor.Block(request.Reason);
        await _vendors.SaveChangesAsync(ct);
    }
}
