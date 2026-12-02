using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Domain.Finance;

/// <summary>A cost that is not a carrier invoice (fuel, tolls, handling, …), optionally charged to a shipment.</summary>
public sealed class Expense : AuditableEntity
{
    public Guid? ShipmentId { get; private set; }
    public Guid? VendorId { get; private set; }
    public ExpenseCategory Category { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = default!;
    public DateOnly IncurredOn { get; private set; }

    private Expense() { }

    public static Expense Record(
        Guid? shipmentId, Guid? vendorId, ExpenseCategory category, string description, decimal amount, string currency, DateOnly incurredOn)
    {
        var expense = new Expense
        {
            ShipmentId = shipmentId,
            VendorId = vendorId,
            Category = category,
            Description = Guard.NotEmpty(description, ExpenseFields.Description),
            Amount = Guard.Positive(amount, ExpenseFields.Amount),
            Currency = Guard.NotEmpty(currency, ExpenseFields.Currency).ToUpperInvariant(),
            IncurredOn = incurredOn
        };
        expense.Raise(new ExpenseRecorded(expense.Id, expense.ShipmentId, expense.Amount, expense.Currency));
        return expense;
    }
}
