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

public sealed record RegisterVendorCommand(
    string Code, string Name, VendorType Type, string Email, string? Phone, string? TaxNumber, AddressDto Address) : IRequest<CreatedResponse>;

public sealed record ApproveVendorCommand(Guid Id) : IRequest;

public sealed record BlockVendorCommand(Guid Id, string Reason) : IRequest;

public sealed record VendorDto(Guid Id, string Code, string Name, VendorType Type, VendorStatus Status, string Email, string? Phone, string City, string? BlockReason);

public sealed record GetVendorsQuery(VendorType? Type, VendorStatus? Status, string? Search) : IRequest<IReadOnlyList<VendorDto>>;

internal sealed class RegisterVendorValidator : AbstractValidator<RegisterVendorCommand>
{
    public RegisterVendorValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressValidator());
    }
}

internal sealed class BlockVendorValidator : AbstractValidator<BlockVendorCommand>
{
    public BlockVendorValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}

internal sealed class VendorHandlers :
    IRequestHandler<RegisterVendorCommand, CreatedResponse>,
    IRequestHandler<ApproveVendorCommand>,
    IRequestHandler<BlockVendorCommand>,
    IRequestHandler<GetVendorsQuery, IReadOnlyList<VendorDto>>
{
    private readonly IApplicationDbContext _db;

    public VendorHandlers(IApplicationDbContext db) => _db = db;

    public async Task<CreatedResponse> Handle(RegisterVendorCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Vendors.AnyAsync(v => v.Code == code, ct))
            throw new BusinessRuleException("Vendor.DuplicateCode", $"Vendor code {code} already exists.");

        var vendor = Vendor.Register(code, request.Name, request.Type, request.Email, request.Phone, request.Address.ToDomain(), request.TaxNumber);
        _db.Vendors.Add(vendor);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(vendor.Id, vendor.Code);
    }

    public async Task Handle(ApproveVendorCommand request, CancellationToken ct)
    {
        var vendor = await FindAsync(request.Id, ct);
        vendor.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(BlockVendorCommand request, CancellationToken ct)
    {
        var vendor = await FindAsync(request.Id, ct);
        vendor.Block(request.Reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<VendorDto>> Handle(GetVendorsQuery request, CancellationToken ct)
    {
        var query = _db.Vendors.AsNoTracking();
        if (request.Type.HasValue) query = query.Where(v => v.Type == request.Type);
        if (request.Status.HasValue) query = query.Where(v => v.Status == request.Status);
        if (!string.IsNullOrWhiteSpace(request.Search))
            query = query.Where(v => v.Name.Contains(request.Search) || v.Code.Contains(request.Search));

        return await query.OrderBy(v => v.Name)
            .Select(v => new VendorDto(v.Id, v.Code, v.Name, v.Type, v.Status, v.Email, v.Phone, v.Address.City, v.BlockReason))
            .ToListAsync(ct);
    }

    private async Task<Vendor> FindAsync(Guid id, CancellationToken ct) =>
        await _db.Vendors.FirstOrDefaultAsync(v => v.Id == id, ct) ?? throw new NotFoundException(nameof(Vendor), id);
}
