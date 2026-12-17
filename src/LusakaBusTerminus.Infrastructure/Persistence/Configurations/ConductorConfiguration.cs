using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class ConductorConfiguration : BaseEntityConfiguration<Conductor>
{
    protected override string TableName => "Conductors";

    protected override void ConfigureEntity(EntityTypeBuilder<Conductor> builder)
    {
        builder.Property(c => c.FullName).IsRequired().HasMaxLength(150);

        builder.Property(c => c.PhoneNumber)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(c => c.NationalId)
            .HasConversion<NrcNumberConverter>()
            .HasMaxLength(11);

        builder.Property(c => c.IsActive).IsRequired();
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();

        builder.HasIndex(c => c.NationalId);
        builder.HasIndex(c => new { c.OperatorId, c.Status });

        builder.HasOne(c => c.Operator)
            .WithMany(o => o.Conductors)
            .HasForeignKey(c => c.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Conductor.Trips is configured from TripConfiguration.
    }
}
