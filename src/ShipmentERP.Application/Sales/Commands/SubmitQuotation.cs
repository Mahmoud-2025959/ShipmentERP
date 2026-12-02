using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Sales;

public sealed record SubmitQuotationCommand(Guid QuotationId) : IRequest<SubmitQuotationResult>;

public sealed record SubmitQuotationResult(QuotationStatus Status, Guid? ApprovalRequestId, string? RequiredRole, bool AutoApproved);

internal sealed class SubmitQuotationHandler : IRequestHandler<SubmitQuotationCommand, SubmitQuotationResult>
{
    private readonly IQuotationRepository _quotations;
    private readonly IApprovalWorkflow _approvals;
    private readonly TimeProvider _timeProvider;

    public SubmitQuotationHandler(IQuotationRepository quotations, IApprovalWorkflow approvals, TimeProvider timeProvider)
    {
        _quotations = quotations;
        _approvals = approvals;
        _timeProvider = timeProvider;
    }

    public async Task<SubmitQuotationResult> Handle(SubmitQuotationCommand request, CancellationToken ct)
    {
        var quotation = await _quotations.GetForUpdateAsync(request.QuotationId, ct);
        quotation.SubmitForApproval(_timeProvider.UtcToday());

        // Policy decides who approves. No matching policy => approved immediately.
        var approval = await _approvals.StartAsync(
            ApprovableDocumentType.Quotation, quotation.Id, quotation.Number, quotation.Total, quotation.Currency, ct);

        if (approval is null)
            quotation.Approve();

        await _quotations.SaveChangesAsync(ct);
        return new SubmitQuotationResult(quotation.Status, approval?.Id, approval?.RequiredRole, approval is null);
    }
}
