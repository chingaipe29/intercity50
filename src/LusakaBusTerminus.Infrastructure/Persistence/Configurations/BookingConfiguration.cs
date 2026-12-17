using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration : BaseEntityConfiguration<Booking>
{
    protected override string TableName => "Bookings";

    protected override void ConfigureEntity(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(b => b.UserId).IsRequired();
        builder.Property(b => b.TripId).IsRequired();

        builder.Property(b => b.BookingReference)
            .HasConversion<BookingReferenceConverter>()
            .IsRequired()
            .HasMaxLength(20); // LUS-20251204-K7M2QX = 19 characters

        builder.ConfigureMoney(b => b.TotalAmount, "TotalAmount");

        builder.Property(b => b.Status).HasConversion<int>().IsRequired();

        builder.Property(b => b.ContactPhone)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(b => b.ContactEmail)
            .HasConversion<EmailAddressConverter>()
            .HasMaxLength(254);

        builder.Property(b => b.ExpiresAt);

        builder.Ignore(b => b.PaidAmount);
        builder.Ignore(b => b.OutstandingAmount);
        builder.Ignore(b => b.RefundDue);

        // A payment callback and the expiry job can touch the same booking at once. Whoever saves second retries.
        builder.AddRowVersion();

        // ---- Indexes ----
        // References are random and permanent, so a plain unique index (not "unique when active") is correct.
        builder.HasIndex(b => b.BookingReference).IsUnique();
        builder.HasIndex(b => new { b.UserId, b.CreatedAt });  // "my bookings"
        builder.HasIndex(b => new { b.TripId, b.Status });     // passenger lists, trip cancellation
        builder.HasIndex(b => new { b.Status, b.ExpiresAt });  // expiry job
        builder.HasIndex(b => b.ContactPhone);                 // counter staff look up by phone

        // ---- Relationships ----
        builder.HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Trip)
            .WithMany(t => t.Bookings)
            .HasForeignKey(b => b.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tickets are part of the Booking aggregate
        builder.HasMany(b => b.Tickets)
            .WithOne(t => t.Booking)
            .HasForeignKey(t => t.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Payments are financial records: Restrict so they can never vanish through a cascade.
        builder.HasMany(b => b.Payments)
            .WithOne(p => p.Booking)
            .HasForeignKey(p => p.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
