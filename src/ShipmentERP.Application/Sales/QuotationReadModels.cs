using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record QuotationLineDto(Guid Id, ChargeType ChargeType, string Description, decimal Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record QuotationListItemDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, string ShipmentRequestNumber,
    string Currency, decimal Total, QuotationStatus Status, DateOnly ValidUntil, DateTime CreatedAtUtc);

public sealed record QuotationDetailsDto(
    Guid Id, string Number, Guid ShipmentRequestId, string ShipmentRequestNumber, Guid CustomerId, string CustomerName,
    string Currency, DateOnly ValidUntil, decimal TaxRate, decimal Subtotal, decimal TaxAmount, decimal Total,
    QuotationStatus Status, string? RejectionReason, Guid? SalesOrderId,
    Guid? PendingApprovalId, string? PendingApprovalRole,
    IReadOnlyList<QuotationLineDto> Lines);
