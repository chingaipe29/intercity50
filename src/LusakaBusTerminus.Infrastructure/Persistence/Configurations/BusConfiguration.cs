using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class BusConfiguration : BaseEntityConfiguration<Bus>
{
    protected override string TableName => "Buses";

    protected override void ConfigureEntity(EntityTypeBuilder<Bus> builder)
    {
        builder.Property(b => b.RegistrationNumber)
            .HasConversion<PlateNumberConverter>()
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(b => b.FleetNumber).HasMaxLength(50);
        builder.Property(b => b.Make).IsRequired().HasMaxLength(100);
        builder.Property(b => b.Model).IsRequired().HasMaxLength(100);
        builder.Property(b => b.YearOfManufacture).IsRequired();
        builder.Property(b => b.Capacity).IsRequired();
        builder.Property(b => b.BusType).HasMaxLength(50);
        builder.Property(b => b.HasAirConditioning).IsRequired();
        builder.Property(b => b.IsActive).IsRequired();
        builder.Property(b => b.Status).HasConversion<int>().IsRequired();

        builder.HasIndex(b => b.RegistrationNumber).IsUniqueWhenActive();

        // "Which buses does this operator have available?"
        builder.HasIndex(b => new { b.OperatorId, b.Status });

        // An operator with buses cannot be hard-deleted.
        builder.HasOne(b => b.Operator)
            .WithMany(o => o.Buses)
            .HasForeignKey(b => b.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Documents belong to the Bus aggregate: removing a bus removes its documents.
        builder.HasMany(b => b.Documents)
            .WithOne(d => d.Bus)
            .HasForeignKey(d => d.BusId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bus.Trips is configured from TripConfiguration (Restrict).
    }
}
