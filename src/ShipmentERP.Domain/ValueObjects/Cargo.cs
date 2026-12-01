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
            throw new BusinessRuleException("Validation.Cargo.Pieces", "Cargo must have at least one piece.");

        return new Cargo
        {
            Description = Guard.NotEmpty(description, "Cargo.Description", 500),
            WeightKg = Guard.Positive(weightKg, "Cargo.WeightKg"),
            VolumeCbm = Guard.NotNegative(volumeCbm, "Cargo.VolumeCbm"),
            Pieces = pieces
        };
    }
}
