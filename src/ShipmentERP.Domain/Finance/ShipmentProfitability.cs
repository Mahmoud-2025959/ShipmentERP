namespace ShipmentERP.Domain.Finance;

/// <summary>
/// Profit of one shipment (step 16 / ERP-10): revenue without tax minus carrier costs and expenses.
/// Before the customer is invoiced the booked (sales order) revenue is used; before the carrier invoices,
/// the approved purchase order amount is used. Both cases are flagged as estimates.
/// </summary>
public sealed record ShipmentProfitability(
    decimal Revenue,
    bool RevenueIsInvoiced,
    decimal CarrierCost,
    bool CarrierCostIsEstimated,
    decimal Expenses)
{
    private const int MarginDecimals = 4;

    public decimal TotalCost => CarrierCost + Expenses;

    public decimal Profit => Revenue - TotalCost;

    /// <summary>Profit as a share of revenue (0.25 = 25 %); null when there is no revenue.</summary>
    public decimal? Margin => Revenue == decimal.Zero ? null : Math.Round(Profit / Revenue, MarginDecimals, MidpointRounding.AwayFromZero);

    public bool IsEstimate => !RevenueIsInvoiced || CarrierCostIsEstimated;
}
