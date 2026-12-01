using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record ShipmentCreated(Guid ShipmentId, string Number, Guid SalesOrderId, Guid CustomerId) : DomainEvent;

public sealed record ShipmentRequiresExternalCarrier(
    Guid ShipmentId, string Number, string OriginCity, string DestinationCity, decimal WeightKg, DateOnly PlannedPickupDate) : DomainEvent;

public sealed record ShipmentAssigned(Guid ShipmentId, string Number, Guid? CarrierVendorId, Guid DriverId, Guid? PreviousDriverId) : DomainEvent;

public sealed record ShipmentDispatched(Guid ShipmentId, string Number, Guid WarehouseId, DateTime DispatchedAtUtc) : DomainEvent;

public sealed record ShipmentStatusChanged(
    Guid ShipmentId, string Number, Guid CustomerId, ShipmentStatus From, ShipmentStatus To, string? Location, DateTime ChangedAtUtc) : DomainEvent;

public sealed record ShipmentDelayed(Guid ShipmentId, string Number, Guid? CarrierVendorId, string Reason, DateOnly PlannedDeliveryDate) : DomainEvent;

public sealed record ShipmentDelivered(Guid ShipmentId, string Number, Guid SalesOrderId, Guid CustomerId, DateTime DeliveredAtUtc, bool WasLate) : DomainEvent;
