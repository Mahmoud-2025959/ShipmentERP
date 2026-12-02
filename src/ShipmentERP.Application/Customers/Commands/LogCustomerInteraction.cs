using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Customers;

/// <summary>Sales logs a call, e-mail or meeting with a customer (communication history). Defaults to now.</summary>
public sealed record LogCustomerInteractionCommand(
    Guid CustomerId, Guid? ContactId, InteractionChannel Channel, InteractionDirection Direction, string Subject, string? Notes,
    DateTime? OccurredAtUtc) : IRequest<Guid>;

internal sealed class LogCustomerInteractionValidator : AbstractValidator<LogCustomerInteractionCommand>
{
    public LogCustomerInteractionValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Channel).IsInEnum();
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(CustomerInteractionFields.Subject.MaxLength);
        RuleFor(x => x.Notes).MaximumLength(CustomerInteractionFields.Notes.MaxLength);
    }
}

internal sealed class LogCustomerInteractionHandler : IRequestHandler<LogCustomerInteractionCommand, Guid>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public LogCustomerInteractionHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(LogCustomerInteractionCommand request, CancellationToken ct)
    {
        var customer = await _db.Customers.AsNoTracking().Include(c => c.Contacts).FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct)
            ?? throw NotFoundException.For<Customer>(request.CustomerId);

        var interaction = CustomerInteraction.Log(
            customer, request.ContactId, request.Channel, request.Direction, request.Subject, request.Notes,
            request.OccurredAtUtc ?? _timeProvider.UtcNow());

        _db.CustomerInteractions.Add(interaction);
        await _db.SaveChangesAsync(ct);
        return interaction.Id;
    }
}
