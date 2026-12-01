using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Events;

public sealed record VendorRegistered(Guid VendorId, string Code, VendorType Type) : DomainEvent;
