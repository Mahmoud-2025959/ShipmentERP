namespace ShipmentERP.Domain.Sales;

/// <summary>Operations whose allowed status is checked on a sales order; used in error messages instead of free text.</summary>
public enum SalesOrderOperation
{
    Fulfil = 1,
    Complete = 2,
    Cancel = 3
}
