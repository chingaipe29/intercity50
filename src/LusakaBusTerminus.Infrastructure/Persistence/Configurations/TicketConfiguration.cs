using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Child of Booking. The Booking relationship is declared in BookingConfiguration.</summary>
public sealed class TicketConfiguration : BaseEntityConfiguration<Ticket>
{
    protected override string TableName => "Tickets";

    protected override void ConfigureEntity(EntityTypeBuilder<Ticket> builder)
    {
        builder.Property(t => t.BookingId).IsRequired();
        builder.Property(t => t.TripId).IsRequired();

        builder.Property(t => t.SeatNumber)
            .HasConversion<SeatNumberConverter>()
            .IsRequired()
            .HasMaxLength(4);

        builder.Property(t => t.PassengerName).IsRequired().HasMaxLength(150);

        builder.Property(t => t.PassengerPhone)
            .HasConversion<PhoneNumberConverter>()
            .HasMaxLength(16);

        builder.Property(t => t.NationalId).HasMaxLength(50); // NRC or passport number

        builder.Property(t => t.QRCodeData).IsRequired().HasMaxLength(64);
        builder.Property(t => t.QRCodeImageUrl).HasMaxLength(500);

        builder.Property(t => t.IsValidated).IsRequired();
        builder.Property(t => t.ValidatedAt);
        builder.Property(t => t.ValidatedByUserId);

        // Scanning a ticket looks it up by its QR token
        builder.HasIndex(t => t.QRCodeData).IsUnique();

        // Boarding lists. Not unique: a cancelled booking's ticket keeps its seat number after the seat is re-sold.
        builder.HasIndex(t => new { t.TripId, t.SeatNumber });

        // The trip the ticket is for (Trip has no Tickets collection)
        builder.HasOne(t => t.Trip)
            .WithMany()
            .HasForeignKey(t => t.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        // Who scanned it (FK only)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.ValidatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
