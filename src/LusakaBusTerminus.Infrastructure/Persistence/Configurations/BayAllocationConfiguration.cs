using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Child of LoadingBay. The LoadingBay relationship is declared in LoadingBayConfiguration.</summary>
public sealed class BayAllocationConfiguration : BaseEntityConfiguration<BayAllocation>
{
    protected override string TableName => "BayAllocations";

    protected override void ConfigureEntity(EntityTypeBuilder<BayAllocation> builder)
    {
        builder.Property(a => a.TripId).IsRequired();
        builder.Property(a => a.LoadingBayId).IsRequired();
        builder.Property(a => a.AllocatedFrom).IsRequired();
        builder.Property(a => a.AllocatedTo);
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();

        builder.Ignore(a => a.IsActive);

        // Overlap checks: "active allocations on this bay in this window"
        builder.HasIndex(a => new { a.LoadingBayId, a.Status, a.AllocatedFrom });

        // "Which bay is this trip at?"
        builder.HasIndex(a => a.TripId);

        builder.HasOne(a => a.Trip)
            .WithMany(t => t.BayAllocations)
            .HasForeignKey(a => a.TripId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
