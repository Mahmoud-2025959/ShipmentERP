using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.ValueObjects;

/// <summary>What is being shipped.</summary>
public sealed record Cargo
{
    public string Description { get; private init; } = default!;
    public decimal WeightKg { get; private init; }
    public decimal VolumeCbm { get; private init; }
    public int Pieces { get; private init; }

    private Cargo() { }

    public static Cargo Create(string description, decimal weightKg, decimal volumeCbm, int pieces)
    {
        if (pieces <= 0)
            throw new BusinessRuleException(ValidationErrors.MustBePositive(CargoFields.Pieces.Name));

        return new Cargo
        {
            Description = Guard.NotEmpty(description, CargoFields.Description),
            WeightKg = Guard.Positive(weightKg, CargoFields.WeightKg),
            VolumeCbm = Guard.NotNegative(volumeCbm, CargoFields.VolumeCbm),
            Pieces = pieces
        };
    }
}
