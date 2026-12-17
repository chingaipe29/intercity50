using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class ParcelConfiguration : BaseEntityConfiguration<Parcel>
{
    protected override string TableName => "Parcels";

    protected override void ConfigureEntity(EntityTypeBuilder<Parcel> builder)
    {
        builder.Property(p => p.TripId).IsRequired();

        builder.Property(p => p.TrackingNumber)
            .HasConversion<TrackingNumberConverter>()
            .IsRequired()
            .HasMaxLength(20); // PCL-20251204-K7M2QX = 19 characters

        builder.Property(p => p.SenderName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.SenderPhone)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(p => p.RecipientName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.RecipientPhone)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(p => p.Origin).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Destination).IsRequired().HasMaxLength(100);

        builder.Property(p => p.WeightKg).HasPrecision(8, 2).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(500);

        builder.ConfigureMoney(p => p.Fee, "Fee");

        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.CollectedAt);
        builder.Property(p => p.CollectedByName).HasMaxLength(150);

        // Two counter staff handing over the same parcel at once: the second save fails instead of double-collecting.
        builder.AddRowVersion();

        // ---- Indexes ----
        builder.HasIndex(p => p.TrackingNumber).IsUnique(); // public tracking lookups; references are permanent
        builder.HasIndex(p => new { p.TripId, p.Status });  // manifest for a trip
        builder.HasIndex(p => new { p.Status, p.Destination }); // "what has arrived here and awaits collection?"
        builder.HasIndex(p => p.RecipientPhone);            // recipient comes to collect
        builder.HasIndex(p => p.SenderPhone);

        // ---- Relationships ----
        builder.HasOne(p => p.Trip)
            .WithMany(t => t.Parcels)
            .HasForeignKey(p => p.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        // The audit trail belongs to the Parcel aggregate
        builder.HasMany(p => p.StatusHistory)
            .WithOne(h => h.Parcel)
            .HasForeignKey(h => h.ParcelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
