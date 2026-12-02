using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Administration;

public sealed record AuditLogDto(
    long Id, DateTime TimestampUtc, string? UserName, AuditAction Action, string EntityName, string EntityId,
    string? ChangedColumns, string? OldValues, string? NewValues);
