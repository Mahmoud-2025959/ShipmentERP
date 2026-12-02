namespace ShipmentERP.Domain.Common;

/// <summary>Builds qualified field names ("Customer.Email") from compiler-checked type and member names.</summary>
public static class FieldName
{
    private const char Separator = '.';

    public static string Of<TEntity>(string member) => $"{typeof(TEntity).Name}{Separator}{member}";
}
