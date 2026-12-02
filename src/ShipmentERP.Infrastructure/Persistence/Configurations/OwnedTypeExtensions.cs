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
            a.Property(p => p.Line1).HasColumnName(prefix + nameof(Address.Line1)).HasMaxLength(AddressFields.Line1.MaxLength).IsRequired();
            a.Property(p => p.City).HasColumnName(prefix + nameof(Address.City)).HasMaxLength(AddressFields.City.MaxLength).IsRequired();
            a.Property(p => p.Country).HasColumnName(prefix + nameof(Address.Country)).HasMaxLength(AddressFields.Country.MaxLength).IsRequired();
            a.Property(p => p.PostalCode).HasColumnName(prefix + nameof(Address.PostalCode)).HasMaxLength(AddressFields.PostalCode.MaxLength);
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
            c.Property(p => p.Description).HasColumnName(ColumnPrefixes.Cargo + nameof(Cargo.Description))
                .HasMaxLength(CargoFields.Description.MaxLength).IsRequired();
            c.Property(p => p.WeightKg).HasColumnName(ColumnPrefixes.Cargo + nameof(Cargo.WeightKg))
                .HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
            c.Property(p => p.VolumeCbm).HasColumnName(ColumnPrefixes.Cargo + nameof(Cargo.VolumeCbm))
                .HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
            c.Property(p => p.Pieces).HasColumnName(ColumnPrefixes.Cargo + nameof(Cargo.Pieces));
        });
        builder.Navigation(navigation).IsRequired();
        return builder;
    }
}
