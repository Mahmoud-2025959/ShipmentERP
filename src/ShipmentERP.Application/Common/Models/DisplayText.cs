using ShipmentERP.Domain.Organization;
namespace ShipmentERP.Application.Common.Models;

/// <summary>Small display fragments used when read models compose text.</summary>
public static class DisplayText
{
    /// <summary>Separator between first and last name ("Karim Fathy").</summary>
    public const string NameSeparator = Employee.NameSeparator;

    /// <summary>Shown when a referenced name cannot be resolved.</summary>
    public const string Unknown = "Unknown";
}
