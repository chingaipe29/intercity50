using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class TripConfiguration : BaseEntityConfiguration<Trip>
{
    protected override string TableName => "Trips";

    protected override void ConfigureEntity(EntityTypeBuilder<Trip> builder)
    {
        builder.Property(t => t.DepartureTime).IsRequired();
        builder.Property(t => t.EstimatedArrivalTime).IsRequired();
        builder.Property(t => t.ActualDepartureTime);
        builder.Property(t => t.ActualArrivalTime);

        builder.ConfigureMoney(t => t.BasePrice, "BasePrice");

        builder.Property(t => t.TotalSeats).IsRequired();
        builder.Property(t => t.AvailableSeats).IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.Notes).HasMaxLength(1000);

        builder.Ignore(t => t.BookedSeats);
        builder.Ignore(t => t.IsFull);
        builder.Ignore(t => t.IsOpenForBooking);

        // Trip.AvailableSeats is a denormalised counter that every booking changes. Without a token, two bookings made
        // at the same moment (different seats) could both write the same counter value. With it, the second save
        // fails and the booking is retried against fresh data.
        builder.AddRowVersion();

        // ---- Performance indexes ----
        builder.HasIndex(t => new { t.RouteId, t.Status, t.DepartureTime }); // passenger trip search
        builder.HasIndex(t => new { t.Status, t.DepartureTime });            // boarding / departure jobs
        builder.HasIndex(t => new { t.OperatorId, t.DepartureTime });        // operator schedule
        builder.HasIndex(t => new { t.BusId, t.DepartureTime });             // overlap checks
        builder.HasIndex(t => new { t.DriverId, t.DepartureTime });
        builder.HasIndex(t => new { t.ConductorId, t.DepartureTime });

        // ---- Relationships (all Restrict: history must not disappear because a bus/route/driver row is removed) ----
        builder.HasOne(t => t.Operator)
            .WithMany(o => o.Trips)
            .HasForeignKey(t => t.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Route)
            .WithMany(r => r.Trips)
            .HasForeignKey(t => t.RouteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Bus)
            .WithMany(b => b.Trips)
            .HasForeignKey(t => t.BusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Driver)
            .WithMany(d => d.Trips)
            .HasForeignKey(t => t.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Conductor)
            .WithMany(c => c.Trips)
            .HasForeignKey(t => t.ConductorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seats belong to the Trip aggregate
        builder.HasMany(t => t.Seats)
            .WithOne(s => s.Trip)
            .HasForeignKey(s => s.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        // Trip.Bookings    -> BookingConfiguration
        // Trip.BayAllocations -> BayAllocationConfiguration (step 3)
        // Trip.Parcels     -> ParcelConfiguration (step 3)
    }
}
