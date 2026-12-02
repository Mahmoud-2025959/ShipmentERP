using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Shipments;

public static class ShipmentErrors
{
    public static readonly Error OrderNotConfirmed = Error.For<Shipment>(
        nameof(OrderNotConfirmed), "A shipment can only be created from a confirmed sales order.");

    public static readonly Error InvalidDates = Error.For<Shipment>(
        nameof(InvalidDates), "Planned delivery cannot be before planned pickup.");

    public static readonly Error WarehouseAfterDispatch = Error.For<Shipment>(
        nameof(WarehouseAfterDispatch), "Warehouse can only be allocated before dispatch.");

    public static readonly Error CarrierRequired = Error.For<Shipment>(
        nameof(CarrierRequired), "This shipment requires an external carrier.");

    public static readonly Error ExternalDriverNeedsCarrier = Error.For<Shipment>(
        nameof(ExternalDriverNeedsCarrier), "External drivers can only be assigned together with their carrier.");

    public static readonly Error DriverNotFromCarrier = Error.For<Shipment>(
        nameof(DriverNotFromCarrier), "The driver must belong to the selected carrier.");

    public static readonly Error NotAssigned = Error.For<Shipment>(
        nameof(NotAssigned), "Assign a driver before dispatching.");

    public static readonly Error NoWarehouse = Error.For<Shipment>(
        nameof(NoWarehouse), "Allocate an origin warehouse before dispatching.");

    public static Error NotACarrier(string vendorCode) => Error.For<Shipment>(
        nameof(NotACarrier), $"Vendor {vendorCode} is not a carrier.");

    public static Error UnsupportedStatus(ShipmentStatus status) => Error.For<Shipment>(
        nameof(UnsupportedStatus), $"Status {status} cannot be set directly.");

    public static readonly Error CarrierNotOrdered = Error.For<Shipment>(
        nameof(CarrierNotOrdered), "The carrier has no approved purchase order for this shipment.");

    public static Error InvalidTransition(ShipmentStatus from, ShipmentStatus to) => Error.For<Shipment>(
        nameof(InvalidTransition), $"Shipment cannot move from {from} to {to}.");
}
