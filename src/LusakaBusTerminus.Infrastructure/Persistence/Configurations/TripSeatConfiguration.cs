using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Child of Trip. The Trip relationship is declared in TripConfiguration.</summary>
public sealed class TripSeatConfiguration : BaseEntityConfiguration<TripSeat>
{
    protected override string TableName => "TripSeats";

    protected override void ConfigureEntity(EntityTypeBuilder<TripSeat> builder)
    {
        builder.Property(s => s.TripId).IsRequired();

        builder.Property(s => s.SeatNumber)
            .HasConversion<SeatNumberConverter>()
            .IsRequired()
            .HasMaxLength(4); // e.g. "12C"

        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.BookingId);
        builder.Property(s => s.ReservedUntil);

        // The seat that two passengers race for: if both read it as Available, the second save fails.
        builder.AddRowVersion();

        // A seat number exists once per trip (this also guarantees seat generation is not duplicated)
        builder.HasIndex(s => new { s.TripId, s.SeatNumber }).IsUnique();

        // "Which seats are free on this trip?"
        builder.HasIndex(s => new { s.TripId, s.Status });

        // Cleanup of lapsed holds
        builder.HasIndex(s => new { s.Status, s.ReservedUntil });

        builder.HasIndex(s => s.BookingId);

        // The booking holding the seat. No inverse collection on Booking. Restrict avoids a second cascade path.
        builder.HasOne(s => s.Booking)
            .WithMany()
            .HasForeignKey(s => s.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
