using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Approvals;
using System.Linq.Expressions;

namespace ShipmentERP.Application.Approvals;

public sealed record ApprovalRequestDto(
    Guid Id, ApprovableDocumentType DocumentType, Guid DocumentId, string DocumentNumber, decimal Amount, string Currency,
    string RequiredRole, ApprovalStatus Status, Guid RequestedByUserId, DateTime RequestedAtUtc,
    Guid? DecidedByUserId, DateTime? DecidedAtUtc, string? DecisionComment);

public sealed record ApprovalHistoryDto(ApprovalAction Action, Guid ActorUserId, string? Comment, DateTime OccurredAtUtc);

public sealed record ApprovalRequestDetailsDto(ApprovalRequestDto Request, IReadOnlyList<ApprovalHistoryDto> History);

internal static class ApprovalRequestProjections
{
    public static readonly Expression<Func<ApprovalRequest, ApprovalRequestDto>> ToDto =
        a => new ApprovalRequestDto(
            a.Id, a.DocumentType, a.DocumentId, a.DocumentNumber, a.Amount, a.Currency, a.RequiredRole, a.Status,
            a.RequestedByUserId, a.RequestedAtUtc, a.DecidedByUserId, a.DecidedAtUtc, a.DecisionComment);

    private static readonly Func<ApprovalRequest, ApprovalRequestDto> CompiledToDto = ToDto.Compile();

    public static ApprovalRequestDto Map(ApprovalRequest request) => CompiledToDto(request);
}
