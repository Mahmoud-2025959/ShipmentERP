using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Events;

public sealed record PaymentRequest(decimal Amount, string Currency, PaymentMethod Method, DateOnly PaidOn, string? Reference);
