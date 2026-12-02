using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.ValueObjects;

/// <summary>Field names and sizes of <see cref="Cargo"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class CargoFields
{
    public static readonly TextField Description = TextField.Of<Cargo>(nameof(Cargo.Description), FieldLengths.CargoDescription);
    public static readonly Field WeightKg = Field.Of<Cargo>(nameof(Cargo.WeightKg));
    public static readonly Field VolumeCbm = Field.Of<Cargo>(nameof(Cargo.VolumeCbm));
    public static readonly Field Pieces = Field.Of<Cargo>(nameof(Cargo.Pieces));
}
