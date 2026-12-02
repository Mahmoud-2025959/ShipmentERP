using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Customers;

/// <summary>Sales records a customer contract (validity and agreed discount). Periods of active contracts must not overlap.</summary>
public sealed record SignCustomerContractCommand(
    Guid CustomerId, string Number, DateOnly StartDate, DateOnly EndDate, decimal DiscountRate, string? Terms) : IRequest<Guid>;

internal sealed class SignCustomerContractValidator : AbstractValidator<SignCustomerContractCommand>
{
    public SignCustomerContractValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Number).NotEmpty().MaximumLength(CustomerContractFields.Number.MaxLength);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.DiscountRate).InclusiveBetween(decimal.Zero, CustomerContract.MaxDiscountRate);
        RuleFor(x => x.Terms).MaximumLength(CustomerContractFields.Terms.MaxLength);
    }
}

internal sealed class SignCustomerContractHandler : IRequestHandler<SignCustomerContractCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public SignCustomerContractHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(SignCustomerContractCommand request, CancellationToken ct)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct)
            ?? throw NotFoundException.For<Customer>(request.CustomerId);

        var contract = CustomerContract.Sign(request.Number, customer, request.StartDate, request.EndDate, request.DiscountRate, request.Terms);
        if (await _db.CustomerContracts.AnyAsync(c => c.Number == contract.Number, ct))
            throw new BusinessRuleException(CustomerContractErrors.DuplicateNumber(contract.Number));
        if (await _db.CustomerContracts.AnyAsync(c =>
                c.CustomerId == customer.Id && c.Status == ContractStatus.Active &&
                c.StartDate <= contract.EndDate && c.EndDate >= contract.StartDate, ct))
            throw new BusinessRuleException(CustomerContractErrors.OverlappingContract);

        _db.CustomerContracts.Add(contract);
        await _db.SaveChangesAsync(ct);
        return contract.Id;
    }
}
