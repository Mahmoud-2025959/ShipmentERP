using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Finance;

public sealed record GetExpensesQuery(Guid? ShipmentId, ExpenseCategory? Category, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<ExpenseDto>>;

internal sealed class GetExpensesHandler : IRequestHandler<GetExpensesQuery, PagedResult<ExpenseDto>>
{
    private readonly IApplicationDbContext _db;

    public GetExpensesHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<ExpenseDto>> Handle(GetExpensesQuery request, CancellationToken ct)
    {
        var expenses = _db.Expenses.AsNoTracking();
        if (request.ShipmentId.HasValue) expenses = expenses.Where(e => e.ShipmentId == request.ShipmentId);
        if (request.Category.HasValue) expenses = expenses.Where(e => e.Category == request.Category);

        return (from e in expenses
                join s in _db.Shipments on e.ShipmentId equals (Guid?)s.Id into shipments
                from s in shipments.DefaultIfEmpty()
                orderby e.IncurredOn descending
                select new ExpenseDto(
                    e.Id, e.ShipmentId, s != null ? s.Number : null, e.VendorId, e.Category, e.Description, e.Amount, e.Currency, e.IncurredOn))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
