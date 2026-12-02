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

public sealed record GetCustomerInvoicesQuery(
    Guid? CustomerId, CustomerInvoiceStatus? Status, bool? OverdueOnly, Guid? ShipmentId = null, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<CustomerInvoiceDto>>;

internal sealed class GetCustomerInvoicesHandler : IRequestHandler<GetCustomerInvoicesQuery, PagedResult<CustomerInvoiceDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetCustomerInvoicesHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task<PagedResult<CustomerInvoiceDto>> Handle(GetCustomerInvoicesQuery request, CancellationToken ct)
    {
        var today = _timeProvider.UtcToday();
        var invoices = _db.CustomerInvoices.AsNoTracking();
        if (request.CustomerId.HasValue) invoices = invoices.Where(i => i.CustomerId == request.CustomerId);
        if (request.Status.HasValue) invoices = invoices.Where(i => i.Status == request.Status);
        if (request.ShipmentId.HasValue) invoices = invoices.Where(i => i.ShipmentId == request.ShipmentId);
        if (request.OverdueOnly == true)
            invoices = invoices.Where(i => InvoiceProjections.OpenCustomerStatuses.Contains(i.Status) && i.DueDate < today);

        return _db.ProjectCustomerInvoices(invoices, today).ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
