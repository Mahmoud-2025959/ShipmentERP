namespace ShipmentERP.Domain.Common;

/// <summary>Standard column sizes. Each number appears only here; fields pick the size that fits their meaning.</summary>
public static class FieldLengths
{
    public const int CurrencyCode = 3;
    public const int Code = 20;
    public const int PostalCode = 20;
    public const int VehiclePlate = 20;
    public const int DocumentNumber = 30;
    public const int Phone = 30;
    public const int TaxNumber = 50;
    public const int LicenseNumber = 50;
    public const int Sku = 50;
    public const int Identifier = 64;
    public const int ShortName = 100;
    public const int RoleName = 100;
    public const int PersonName = 150;
    public const int PolicyName = 150;
    public const int Name = 200;
    public const int AddressLine = 200;
    public const int Location = 200;
    public const int Reference = 200;
    public const int UserName = 256;
    public const int Email = 256;
    public const int LineDescription = 300;
    public const int Reason = 500;
    public const int Description = 500;
    public const int CargoDescription = 500;
    public const int LongText = 1000;
    public const int ChangedColumns = 2000;
    public const int MessageBody = 4000;
}
