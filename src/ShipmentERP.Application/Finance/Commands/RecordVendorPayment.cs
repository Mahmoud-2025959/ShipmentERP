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

/// <summary>Step 15: Finance pays an approved vendor invoice.</summary>
public sealed record RecordVendorPaymentCommand(
    Guid VendorInvoiceId, decimal Amount, string Currency, PaymentMethod Method, DateOnly PaidOn, string? Reference)
    : IRequest<CreatedResponse>;

internal sealed class RecordVendorPaymentValidator : AbstractValidator<RecordVendorPaymentCommand>
{
    public RecordVendorPaymentValidator()
    {
        RuleFor(x => x.VendorInvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(decimal.Zero);
        RuleFor(x => x.Currency).NotEmpty().Length(PaymentFields.Currency.MaxLength);
        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x.Reference).MaximumLength(PaymentFields.Reference.MaxLength);
    }
}

internal sealed class RecordVendorPaymentHandler : IRequestHandler<RecordVendorPaymentCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IVendorInvoiceRepository _invoices;
    private readonly IDocumentNumberGenerator _numbers;

    public RecordVendorPaymentHandler(IApplicationDbContext db, IVendorInvoiceRepository invoices, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _invoices = invoices;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(RecordVendorPaymentCommand request, CancellationToken ct)
    {
        var invoice = await _invoices.GetForUpdateAsync(request.VendorInvoiceId, ct);
        var number = await _numbers.NextAsync(DocumentSequence.Payment, ct);

        var payment = Payment.Pay(number, invoice, request.Amount, request.Currency, request.Method, request.PaidOn, request.Reference);
        _db.Payments.Add(payment);

        await _invoices.SaveChangesAsync(ct);
        return new CreatedResponse(payment.Id, payment.Number);
    }
}
