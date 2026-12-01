using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal static class OwnedTypeExtensions
{
    public static EntityTypeBuilder<TOwner> OwnsAddress<TOwner>(
        this EntityTypeBuilder<TOwner> builder, Expression<Func<TOwner, Address?>> navigation, string prefix)
        where TOwner : class
    {
        builder.OwnsOne(navigation, a =>
        {
            a.Property(p => p.Line1).HasColumnName($"{prefix}Line1").HasMaxLength(200).IsRequired();
            a.Property(p => p.City).HasColumnName($"{prefix}City").HasMaxLength(100).IsRequired();
            a.Property(p => p.Country).HasColumnName($"{prefix}Country").HasMaxLength(100).IsRequired();
            a.Property(p => p.PostalCode).HasColumnName($"{prefix}PostalCode").HasMaxLength(20);
        });
        builder.Navigation(navigation).IsRequired();
        return builder;
    }

    public static EntityTypeBuilder<TOwner> OwnsCargo<TOwner>(
        this EntityTypeBuilder<TOwner> builder, Expression<Func<TOwner, Cargo?>> navigation)
        where TOwner : class
    {
        builder.OwnsOne(navigation, c =>
        {
            c.Property(p => p.Description).HasColumnName("CargoDescription").HasMaxLength(500).IsRequired();
            c.Property(p => p.WeightKg).HasColumnName("CargoWeightKg").HasPrecision(12, 3);
            c.Property(p => p.VolumeCbm).HasColumnName("CargoVolumeCbm").HasPrecision(12, 3);
            c.Property(p => p.Pieces).HasColumnName("CargoPieces");
        });
        builder.Navigation(navigation).IsRequired();
        return builder;
    }
}
