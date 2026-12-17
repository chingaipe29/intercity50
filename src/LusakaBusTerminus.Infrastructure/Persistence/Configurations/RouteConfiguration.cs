using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class RouteConfiguration : BaseEntityConfiguration<Route>
{
    protected override string TableName => "Routes";

    protected override void ConfigureEntity(EntityTypeBuilder<Route> builder)
    {
        builder.Property(r => r.Origin).IsRequired().HasMaxLength(100);
        builder.Property(r => r.Destination).IsRequired().HasMaxLength(100);
        builder.Property(r => r.OriginTerminal).HasMaxLength(100);
        builder.Property(r => r.DestinationTerminal).HasMaxLength(100);
        builder.Property(r => r.DistanceKm).HasPrecision(8, 2);
        builder.Property(r => r.EstimatedDurationMinutes);
        builder.Property(r => r.IsActive).IsRequired();

        // No duplicate route for the same origin/destination/terminals. Also serves route searches by origin + destination.
        builder.HasIndex(r => new { r.Origin, r.Destination, r.OriginTerminal, r.DestinationTerminal })
            .IsUniqueWhenActive();

        // Route.Trips is configured from TripConfiguration.
    }
}
