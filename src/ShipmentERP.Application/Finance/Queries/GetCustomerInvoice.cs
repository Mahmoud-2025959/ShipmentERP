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

public sealed record GetCustomerInvoiceQuery(Guid Id) : IRequest<CustomerInvoiceDto>;

internal sealed class GetCustomerInvoiceHandler : IRequestHandler<GetCustomerInvoiceQuery, CustomerInvoiceDto>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetCustomerInvoiceHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<CustomerInvoiceDto> Handle(GetCustomerInvoiceQuery request, CancellationToken ct) =>
        await _db.ProjectCustomerInvoices(_db.CustomerInvoices.AsNoTracking().Where(i => i.Id == request.Id), _timeProvider.UtcToday())
            .FirstOrDefaultAsync(ct)
        ?? throw NotFoundException.For<CustomerInvoice>(request.Id);
}
