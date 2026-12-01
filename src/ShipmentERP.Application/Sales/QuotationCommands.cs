using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record QuotationLineInput(ChargeType ChargeType, string Description, decimal Quantity, decimal UnitPrice);

public sealed record CreateQuotationCommand(
    Guid ShipmentRequestId, string Currency, DateOnly ValidUntil, decimal TaxRate, IReadOnlyList<QuotationLineInput> Lines)
    : IRequest<CreatedResponse>;

public sealed record AddQuotationLineCommand(Guid QuotationId, QuotationLineInput Line) : IRequest<Guid>;

public sealed record RemoveQuotationLineCommand(Guid QuotationId, Guid LineId) : IRequest;

public sealed record SubmitQuotationCommand(Guid QuotationId) : IRequest<SubmitQuotationResult>;

public sealed record SubmitQuotationResult(QuotationStatus Status, Guid? ApprovalRequestId, string? RequiredRole, bool AutoApproved);

public sealed record ReviseQuotationCommand(Guid QuotationId) : IRequest;

internal sealed class QuotationLineValidator : AbstractValidator<QuotationLineInput>
{
    public QuotationLineValidator()
    {
        RuleFor(x => x.ChargeType).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CreateQuotationValidator : AbstractValidator<CreateQuotationCommand>
{
    public CreateQuotationValidator()
    {
        RuleFor(x => x.ShipmentRequestId).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.TaxRate).InclusiveBetween(0, 1);
        RuleFor(x => x.Lines).NotNull();
        RuleForEach(x => x.Lines).SetValidator(new QuotationLineValidator());
    }
}

internal sealed class AddQuotationLineValidator : AbstractValidator<AddQuotationLineCommand>
{
    public AddQuotationLineValidator() => RuleFor(x => x.Line).NotNull().SetValidator(new QuotationLineValidator());
}

internal sealed class QuotationCommandHandlers :
    IRequestHandler<CreateQuotationCommand, CreatedResponse>,
    IRequestHandler<AddQuotationLineCommand, Guid>,
    IRequestHandler<RemoveQuotationLineCommand>,
    IRequestHandler<SubmitQuotationCommand, SubmitQuotationResult>,
    IRequestHandler<ReviseQuotationCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly IApprovalWorkflow _approvals;
    private readonly TimeProvider _timeProvider;

    public QuotationCommandHandlers(
        IApplicationDbContext db, IDocumentNumberGenerator numbers, IApprovalWorkflow approvals, TimeProvider timeProvider)
    {
        _db = db;
        _numbers = numbers;
        _approvals = approvals;
        _timeProvider = timeProvider;
    }

    public async Task<CreatedResponse> Handle(CreateQuotationCommand request, CancellationToken ct)
    {
        var shipmentRequest = await _db.ShipmentRequests.FirstOrDefaultAsync(r => r.Id == request.ShipmentRequestId, ct)
            ?? throw new NotFoundException("ShipmentRequest", request.ShipmentRequestId);

        var number = await _numbers.NextAsync(DocumentSequence.Quotation, ct);
        var quotation = Quotation.CreateFor(shipmentRequest, number, request.Currency, request.ValidUntil, request.TaxRate);

        foreach (var line in request.Lines)
            quotation.AddLine(line.ChargeType, line.Description, line.Quantity, line.UnitPrice);

        _db.Quotations.Add(quotation);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(quotation.Id, quotation.Number);
    }

    public async Task<Guid> Handle(AddQuotationLineCommand request, CancellationToken ct)
    {
        var quotation = await LoadAsync(request.QuotationId, ct);
        var l = request.Line;
        var line = quotation.AddLine(l.ChargeType, l.Description, l.Quantity, l.UnitPrice);
        await _db.SaveChangesAsync(ct);
        return line.Id;
    }

    public async Task Handle(RemoveQuotationLineCommand request, CancellationToken ct)
    {
        var quotation = await LoadAsync(request.QuotationId, ct);
        quotation.RemoveLine(request.LineId);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<SubmitQuotationResult> Handle(SubmitQuotationCommand request, CancellationToken ct)
    {
        var quotation = await LoadAsync(request.QuotationId, ct);
        quotation.SubmitForApproval(DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime));

        // Policy decides who approves. No matching policy => approved immediately.
        var approval = await _approvals.StartAsync(
            ApprovableDocumentType.Quotation, quotation.Id, quotation.Number, quotation.Total, quotation.Currency, ct);

        if (approval is null)
            quotation.Approve();

        await _db.SaveChangesAsync(ct);
        return new SubmitQuotationResult(quotation.Status, approval?.Id, approval?.RequiredRole, approval is null);
    }

    public async Task Handle(ReviseQuotationCommand request, CancellationToken ct)
    {
        var quotation = await LoadAsync(request.QuotationId, ct);
        quotation.Revise();
        await _db.SaveChangesAsync(ct);
    }

    private async Task<Quotation> LoadAsync(Guid id, CancellationToken ct) =>
        await _db.Quotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.Id == id, ct)
        ?? throw new NotFoundException(nameof(Quotation), id);
}
