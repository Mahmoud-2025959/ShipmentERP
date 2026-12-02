namespace ShipmentERP.Application.Common.Exceptions;

public sealed class NotFoundException : Exception
{
    private NotFoundException(string entityName, object key)
        : base($"{entityName} '{key}' was not found.")
    {
    }

    /// <summary>The entity name comes from the type, so it can never be misspelled.</summary>
    public static NotFoundException For<TEntity>(object key) => new(typeof(TEntity).Name, key);
}
