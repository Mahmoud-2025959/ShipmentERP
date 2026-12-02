using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.UnitTests.Domain;

public class WarehouseTests
{
    private const string Sku = "TV-55";
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static Warehouse NewWarehouse(decimal capacityCbm = 1_000m) =>
        Warehouse.Create("wh-cai", "Cairo Hub", Address.Create("Ring Road km 20", "Cairo", "Egypt"), capacityCbm);

    private static Shipment NewShipment(Guid? warehouseId = null)
    {
        var (_, _, order) = TestData.ConfirmedOrder();
        var shipment = Shipment.CreateFromSalesOrder(order, "SH-2026-000001", TestData.Today.AddDays(1), TestData.Today.AddDays(3), TestData.Now);
        shipment.AllocateWarehouse(warehouseId ?? WarehouseId);
        return shipment;
    }

    private static InventoryItem NewItem(Guid customerId, decimal received = 100m)
    {
        var item = InventoryItem.Register(WarehouseId, customerId, "tv-55 ", "LED TV 55\"", 0.2m);
        item.Receive(received, "GRN-1", TestData.Now);
        return item;
    }

    [Fact]
    public void Receiving_goods_increases_stock_and_records_a_movement()
    {
        var item = NewItem(Guid.NewGuid(), 100m);

        item.Sku.Should().Be(Sku);
        item.QuantityOnHand.Should().Be(100m);
        item.VolumeOnHandCbm.Should().Be(20m);
        item.Movements.Should().ContainSingle(m => m.Type == InventoryMovementType.Receipt && m.QuantityChange == 100m);
        item.DomainEvents.Should().ContainSingle(e => e is GoodsReceived);
    }

    [Fact] // ERP-05
    public void Dispatching_for_a_shipment_records_an_outgoing_movement_linked_to_the_shipment()
    {
        var shipment = NewShipment();
        var item = NewItem(shipment.CustomerId, 100m);

        var movement = item.DispatchFor(shipment, 40m, TestData.Now);

        item.QuantityOnHand.Should().Be(60m);
        movement.Type.Should().Be(InventoryMovementType.Dispatch);
        movement.QuantityChange.Should().Be(-40m);
        movement.ShipmentId.Should().Be(shipment.Id);
        movement.Reference.Should().Be(shipment.Number);
        item.DomainEvents.Should().Contain(e => e is GoodsDispatched);
    }

    [Fact]
    public void Stock_can_never_go_negative()
    {
        var shipment = NewShipment();
        var item = NewItem(shipment.CustomerId, 10m);

        var act = () => item.DispatchFor(shipment, 11m, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(InventoryErrors.InsufficientStock(Sku, 10m));
    }

    [Fact]
    public void Another_customers_goods_cannot_be_dispatched_for_a_shipment()
    {
        var shipment = NewShipment();
        var item = NewItem(Guid.NewGuid());

        var act = () => item.DispatchFor(shipment, 1m, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(InventoryErrors.CustomerMismatch);
    }

    [Fact]
    public void Goods_must_be_dispatched_from_the_shipment_origin_warehouse()
    {
        var shipment = NewShipment(Guid.NewGuid());
        var item = NewItem(shipment.CustomerId);

        var act = () => item.DispatchFor(shipment, 1m, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(InventoryErrors.WarehouseMismatch);
    }

    [Fact]
    public void Damaged_goods_are_written_off_with_a_reason()
    {
        var item = NewItem(Guid.NewGuid(), 10m);

        item.ReportLoss(InventoryMovementType.Damaged, 2m, "Forklift accident", TestData.Now);

        item.QuantityOnHand.Should().Be(8m);
        item.Movements.Should().Contain(m => m.Type == InventoryMovementType.Damaged && m.Reason == "Forklift accident");
        item.DomainEvents.Should().Contain(e => e is GoodsLossReported);
    }

    [Fact]
    public void A_receipt_is_not_a_loss()
    {
        var item = NewItem(Guid.NewGuid(), 10m);

        var act = () => item.ReportLoss(InventoryMovementType.Receipt, 1m, "Wrong type", TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(InventoryErrors.NotALoss(InventoryMovementType.Receipt));
    }

    [Fact]
    public void A_warehouse_refuses_goods_beyond_its_capacity()
    {
        var warehouse = NewWarehouse(100m);

        var act = () => warehouse.EnsureCanStore(usedCbm: 90m, additionalCbm: 20m);

        warehouse.Code.Should().Be("WH-CAI");
        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(WarehouseErrors.CapacityExceeded(10m));
        warehouse.Utilization(90m).Should().Be(0.9m);
    }
}
