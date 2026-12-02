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

public sealed record ApproveVendorCommand(Guid Id) : IRequest;

internal sealed class ApproveVendorHandler : IRequestHandler<ApproveVendorCommand>
{
    private readonly IVendorRepository _vendors;

    public ApproveVendorHandler(IVendorRepository vendors) => _vendors = vendors;

    public async Task Handle(ApproveVendorCommand request, CancellationToken ct)
    {
        var vendor = await _vendors.GetForUpdateAsync(request.Id, ct);
        vendor.Approve();
        await _vendors.SaveChangesAsync(ct);
    }
}
