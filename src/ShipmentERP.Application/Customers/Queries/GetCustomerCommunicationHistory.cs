using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Customers;

/// <summary>
/// Customer communication history: what Sales logged (calls, e-mails, meetings) together with what the system sent
/// (shipment and invoice notifications), newest first.
/// </summary>
public sealed record GetCustomerCommunicationHistoryQuery(Guid CustomerId, int Take = 50) : IRequest<IReadOnlyList<CommunicationEntryDto>>;

internal sealed class GetCustomerCommunicationHistoryHandler
    : IRequestHandler<GetCustomerCommunicationHistoryQuery, IReadOnlyList<CommunicationEntryDto>>
{
    private const int MaxTake = 200;

    private readonly IApplicationDbContext _db;

    public GetCustomerCommunicationHistoryHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<CommunicationEntryDto>> Handle(GetCustomerCommunicationHistoryQuery request, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
            throw NotFoundException.For<Customer>(request.CustomerId);

        var take = Math.Clamp(request.Take, 1, MaxTake);

        var interactions = await (
            from i in _db.CustomerInteractions.AsNoTracking()
            join contact in _db.CustomerContacts on i.ContactId equals (Guid?)contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            where i.CustomerId == request.CustomerId
            orderby i.OccurredAtUtc descending
            select new { i.OccurredAtUtc, i.Channel, i.Direction, i.Subject, i.Notes, ContactName = contact == null ? null : contact.FullName })
            .Take(take)
            .ToListAsync(ct);

        var notifications = await _db.Notifications.AsNoTracking()
            .Where(n => n.CustomerId == request.CustomerId && n.Status == NotificationStatus.Sent)
            .OrderByDescending(n => n.SentAtUtc ?? n.CreatedAtUtc)
            .Take(take)
            .Select(n => new { SentAtUtc = n.SentAtUtc ?? n.CreatedAtUtc, n.Channel, n.Subject, n.Recipient })
            .ToListAsync(ct);

        return interactions
            .Select(i => new CommunicationEntryDto(
                i.OccurredAtUtc, CommunicationSource.Interaction, i.Channel.ToString(), i.Direction.ToString(), i.Subject, i.Notes, i.ContactName))
            .Concat(notifications.Select(n => new CommunicationEntryDto(
                n.SentAtUtc, CommunicationSource.SystemNotification, n.Channel.ToString(), InteractionDirection.Outbound.ToString(),
                n.Subject, n.Recipient, null)))
            .OrderByDescending(e => e.OccurredAtUtc)
            .Take(take)
            .ToList();
    }
}
