using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Append-only child of Parcel. The Parcel relationship is declared in ParcelConfiguration.</summary>
public sealed class ParcelStatusHistoryConfiguration : BaseEntityConfiguration<ParcelStatusHistory>
{
    protected override string TableName => "ParcelStatusHistory";

    protected override void ConfigureEntity(EntityTypeBuilder<ParcelStatusHistory> builder)
    {
        builder.Property(h => h.ParcelId).IsRequired();
        builder.Property(h => h.Status).HasConversion<int>().IsRequired();
        builder.Property(h => h.Notes).HasMaxLength(500);
        builder.Property(h => h.ChangedByUserId);

        // Timeline of one parcel, in order
        builder.HasIndex(h => new { h.ParcelId, h.CreatedAt });

        // Staff member who made the change (FK only)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(h => h.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
