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

/// <summary>Finance records money received from the customer for an invoice.</summary>
public sealed record RecordCustomerPaymentCommand(
    Guid CustomerInvoiceId, decimal Amount, string Currency, PaymentMethod Method, DateOnly PaidOn, string? Reference)
    : IRequest<CreatedResponse>;

internal sealed class RecordCustomerPaymentValidator : AbstractValidator<RecordCustomerPaymentCommand>
{
    public RecordCustomerPaymentValidator()
    {
        RuleFor(x => x.CustomerInvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(decimal.Zero);
        RuleFor(x => x.Currency).NotEmpty().Length(PaymentFields.Currency.MaxLength);
        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x.Reference).MaximumLength(PaymentFields.Reference.MaxLength);
    }
}

internal sealed class RecordCustomerPaymentHandler : IRequestHandler<RecordCustomerPaymentCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly ICustomerInvoiceRepository _invoices;
    private readonly IDocumentNumberGenerator _numbers;

    public RecordCustomerPaymentHandler(IApplicationDbContext db, ICustomerInvoiceRepository invoices, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _invoices = invoices;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(RecordCustomerPaymentCommand request, CancellationToken ct)
    {
        var invoice = await _invoices.GetForUpdateAsync(request.CustomerInvoiceId, ct);
        var number = await _numbers.NextAsync(DocumentSequence.Payment, ct);

        var payment = Payment.Receive(number, invoice, request.Amount, request.Currency, request.Method, request.PaidOn, request.Reference);
        _db.Payments.Add(payment);

        await _invoices.SaveChangesAsync(ct);
        return new CreatedResponse(payment.Id, payment.Number);
    }
}
