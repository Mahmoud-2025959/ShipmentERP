using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Customers;

public sealed record GetCustomerContractsQuery(Guid? CustomerId, ContractStatus? Status) : IRequest<IReadOnlyList<CustomerContractDto>>;

internal sealed class GetCustomerContractsHandler : IRequestHandler<GetCustomerContractsQuery, IReadOnlyList<CustomerContractDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetCustomerContractsHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<CustomerContractDto>> Handle(GetCustomerContractsQuery request, CancellationToken ct)
    {
        var contracts = _db.CustomerContracts.AsNoTracking();
        if (request.CustomerId.HasValue) contracts = contracts.Where(c => c.CustomerId == request.CustomerId);
        if (request.Status.HasValue) contracts = contracts.Where(c => c.Status == request.Status);

        var rows = await (
            from c in contracts
            join customer in _db.Customers on c.CustomerId equals customer.Id
            orderby customer.Name, c.StartDate descending
            select new { c, CustomerName = customer.Name })
            .ToListAsync(ct);

        var today = _timeProvider.UtcToday();
        return rows.Select(r => new CustomerContractDto(
            r.c.Id, r.c.Number, r.c.CustomerId, r.CustomerName, r.c.StartDate, r.c.EndDate, r.c.DiscountRate, r.c.Terms, r.c.Status,
            r.c.IsEffectiveOn(today), r.c.TerminationReason)).ToList();
    }
}
