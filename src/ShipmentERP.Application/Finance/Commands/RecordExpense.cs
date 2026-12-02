using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Finance;

/// <summary>Finance records a cost that is not a carrier invoice, optionally charged to a shipment.</summary>
public sealed record RecordExpenseCommand(
    Guid? ShipmentId, Guid? VendorId, ExpenseCategory Category, string Description, decimal Amount, string Currency, DateOnly IncurredOn)
    : IRequest<CreatedResponse>;

internal sealed class RecordExpenseValidator : AbstractValidator<RecordExpenseCommand>
{
    public RecordExpenseValidator()
    {
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(ExpenseFields.Description.MaxLength);
        RuleFor(x => x.Amount).GreaterThan(decimal.Zero);
        RuleFor(x => x.Currency).NotEmpty().Length(ExpenseFields.Currency.MaxLength);
    }
}

internal sealed class RecordExpenseHandler : IRequestHandler<RecordExpenseCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;

    public RecordExpenseHandler(IApplicationDbContext db) => _db = db;

    public async Task<CreatedResponse> Handle(RecordExpenseCommand request, CancellationToken ct)
    {
        if (request.ShipmentId.HasValue && !await _db.Shipments.AnyAsync(s => s.Id == request.ShipmentId, ct))
            throw NotFoundException.For<Shipment>(request.ShipmentId.Value);

        var expense = Expense.Record(
            request.ShipmentId, request.VendorId, request.Category, request.Description, request.Amount, request.Currency, request.IncurredOn);
        _db.Expenses.Add(expense);

        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(expense.Id);
    }
}
