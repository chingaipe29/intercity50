using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class LoadingBayConfiguration : BaseEntityConfiguration<LoadingBay>
{
    protected override string TableName => "LoadingBays";

    protected override void ConfigureEntity(EntityTypeBuilder<LoadingBay> builder)
    {
        builder.Property(b => b.BayNumber).IsRequired().HasMaxLength(20);
        builder.Property(b => b.Name).HasMaxLength(100);
        builder.Property(b => b.Status).HasConversion<int>().IsRequired();
        builder.Property(b => b.Capacity);
        builder.Property(b => b.LocationDescription).HasMaxLength(300);

        builder.Ignore(b => b.EffectiveCapacity);

        builder.HasIndex(b => b.BayNumber).IsUniqueWhenActive();
        builder.HasIndex(b => b.Status);

        // Allocations belong to the LoadingBay aggregate.
        // No row-version here on purpose: LoadingBay.Allocate only adds an allocation row and does not touch the bay row,
        // so a token on the bay would never fire. Allocations are staff-driven and low-volume; if two staff ever race for
        // the same slot, add a unique index on the slot rather than a token.
        builder.HasMany(b => b.Allocations)
            .WithOne(a => a.LoadingBay)
            .HasForeignKey(a => a.LoadingBayId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
