namespace ShipmentERP.Domain.Enums;

public enum DriverType
{
    /// <summary>Company employee. Personal data lives on the Employee record.</summary>
    Internal = 1,
    /// <summary>Driver working for an external carrier vendor.</summary>
    External = 2
}
