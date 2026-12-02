namespace ShipmentERP.Domain.Common;

/// <summary>
/// A named business field ("Customer.CreditLimit"). Names are built from compiler-checked type and member names.
/// </summary>
public record Field(string Name)
{
    public static Field Of<TEntity>(string member) => new(FieldName.Of<TEntity>(member));
}

/// <summary>
/// A text field with its maximum length. It is the single source of truth for that length:
/// the domain guard, the EF Core column size and the API validator all read it from here.
/// </summary>
public sealed record TextField(string Name, int MaxLength) : Field(Name)
{
    public static TextField Of<TEntity>(string member, int maxLength) => new(FieldName.Of<TEntity>(member), maxLength);
}
