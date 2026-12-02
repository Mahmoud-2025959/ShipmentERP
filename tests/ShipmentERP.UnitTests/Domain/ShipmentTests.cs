using ShipmentERP.Domain;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.UnitTests.Domain;

public class ShipmentTests
{
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid DriverId = Guid.NewGuid();
    private static readonly Guid CarrierId = Guid.NewGuid();

    private static (SalesOrder Order, Shipment Shipment) NewShipment()
    {
        var (_, _, order) = TestData.ConfirmedOrder();
        var shipment = Shipment.CreateFromSalesOrder(order, "SH-2026-000001", TestData.Today.AddDays(3), TestData.Today.AddDays(5), TestData.Now);
        return (order, shipment);
    }

    [Fact] // ERP-03
    public void Creating_a_shipment_starts_its_lifecycle_and_order_fulfilment()
    {
        var (order, shipment) = NewShipment();

        shipment.Status.Should().Be(ShipmentStatus.Created);
        shipment.SalesOrderId.Should().Be(order.Id);
        shipment.CustomerId.Should().Be(order.CustomerId);
        shipment.TrackingEvents.Should().ContainSingle(t => t.Status == ShipmentStatus.Created);
        order.Status.Should().Be(SalesOrderStatus.InFulfillment);
    }

    [Fact]
    public void Only_one_shipment_per_confirmed_order()
    {
        var (order, _) = NewShipment();

        var act = () => Shipment.CreateFromSalesOrder(order, "SH-2", TestData.Today, TestData.Today, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(ShipmentErrors.OrderNotConfirmed);
    }

    [Fact] // ERP-04
    public void Assigning_records_the_assignment_and_schedules_the_shipment()
    {
        var (_, shipment) = NewShipment();

        shipment.Assign(null, DriverId, "ABC-123", TestData.Now);

        shipment.Status.Should().Be(ShipmentStatus.Scheduled);
        shipment.ActiveAssignment!.DriverId.Should().Be(DriverId);
        shipment.ActiveAssignment.VehiclePlate.Should().Be("ABC-123");
    }

    [Fact]
    public void Reassigning_releases_the_previous_assignment()
    {
        var (_, shipment) = NewShipment();
        shipment.Assign(null, DriverId, null, TestData.Now);

        var newDriver = Guid.NewGuid();
        shipment.Assign(null, newDriver, null, TestData.Now.AddHours(1));

        shipment.Assignments.Should().HaveCount(2);
        shipment.Assignments.Count(a => a.IsActive).Should().Be(1);
        shipment.ActiveAssignment!.DriverId.Should().Be(newDriver);
    }

    [Fact]
    public void External_carrier_shipment_requires_a_carrier_vendor()
    {
        var (_, shipment) = NewShipment();
        shipment.RequireExternalCarrier("Own fleet fully booked", TestData.Now);

        var act = () => shipment.Assign(null, DriverId, null, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(ShipmentErrors.CarrierRequired);
        shipment.DomainEvents.Should().Contain(e => e is ShipmentRequiresExternalCarrier);
    }

    [Fact]
    public void Cannot_dispatch_before_assignment()
    {
        var (_, shipment) = NewShipment();
        shipment.AllocateWarehouse(WarehouseId);

        var act = () => shipment.Dispatch("Alexandria hub", TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(ShipmentErrors.NotAssigned);
    }

    [Fact]
    public void Cannot_skip_lifecycle_steps()
    {
        var (_, shipment) = NewShipment();

        var act = () => shipment.ConfirmDelivery("Ahmed", null, null, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(ShipmentErrors.InvalidTransition(ShipmentStatus.Created, ShipmentStatus.Delivered));
    }

    [Fact] // ERP-05, ERP-06, ERP-07, ERP-13
    public void Full_lifecycle_keeps_a_traceable_tracking_history()
    {
        var (_, shipment) = NewShipment();

        shipment.RequireExternalCarrier("Own fleet fully booked", TestData.Now);
        shipment.Assign(CarrierId, DriverId, "TRK-77", TestData.Now.AddHours(1));
        shipment.AllocateWarehouse(WarehouseId);
        shipment.Dispatch("Alexandria hub", TestData.Now.AddHours(2));
        shipment.MarkInTransit("Desert road km 90", null, TestData.Now.AddHours(4));
        shipment.ReportDelay("Road closure", "Desert road km 120", TestData.Today.AddDays(6), TestData.Now.AddHours(5));
        shipment.MarkInTransit("Desert road km 150", "Road reopened", TestData.Now.AddHours(8));
        shipment.MarkOutForDelivery("Cairo", TestData.Now.AddDays(5));
        shipment.ConfirmDelivery("Mona Hassan", "POD-5531", "Cairo", TestData.Now.AddDays(5).AddHours(3));

        shipment.Status.Should().Be(ShipmentStatus.Delivered);
        shipment.TrackingEvents.Select(t => t.Status).Should().Equal(
            ShipmentStatus.Created,
            ShipmentStatus.AwaitingCarrier,
            ShipmentStatus.Scheduled,
            ShipmentStatus.Dispatched,
            ShipmentStatus.InTransit,
            ShipmentStatus.Delayed,
            ShipmentStatus.InTransit,
            ShipmentStatus.OutForDelivery,
            ShipmentStatus.Delivered);

        shipment.PlannedDeliveryDate.Should().Be(TestData.Today.AddDays(6));
        shipment.ReceivedByName.Should().Be("Mona Hassan");
        shipment.ActiveAssignment.Should().BeNull();
        shipment.DomainEvents.Should().Contain(e => e is ShipmentDelayed);
        shipment.DomainEvents.OfType<ShipmentDelivered>().Single().WasLate.Should().BeFalse();
    }

    [Fact]
    public void Delivered_after_planned_date_is_late()
    {
        var (_, shipment) = NewShipment();
        shipment.Assign(null, DriverId, null, TestData.Now);
        shipment.AllocateWarehouse(WarehouseId);
        shipment.Dispatch(null, TestData.Now);
        shipment.MarkInTransit(null, null, TestData.Now);
        shipment.MarkOutForDelivery(null, TestData.Now);

        shipment.ConfirmDelivery("Ali", null, null, TestData.Now.AddDays(10));

        shipment.IsLate.Should().BeTrue();
    }

    [Fact]
    public void Dispatched_shipment_cannot_be_cancelled()
    {
        var (_, shipment) = NewShipment();
        shipment.Assign(null, DriverId, null, TestData.Now);
        shipment.AllocateWarehouse(WarehouseId);
        shipment.Dispatch(null, TestData.Now);

        var act = () => shipment.Cancel("Customer changed mind", TestData.Now);

        act.Should().Throw<BusinessRuleException>();
    }
}
