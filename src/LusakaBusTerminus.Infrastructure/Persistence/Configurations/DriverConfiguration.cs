using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class DriverConfiguration : BaseEntityConfiguration<Driver>
{
    protected override string TableName => "Drivers";

    protected override void ConfigureEntity(EntityTypeBuilder<Driver> builder)
    {
        builder.Property(d => d.FullName).IsRequired().HasMaxLength(150);

        builder.Property(d => d.PhoneNumber)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(d => d.LicenseNumber).IsRequired().HasMaxLength(50);
        builder.Property(d => d.LicenseExpiryDate).IsRequired();

        // NRC format 123456/12/1 is 11 characters
        builder.Property(d => d.NationalId)
            .HasConversion<NrcNumberConverter>()
            .HasMaxLength(11);

        builder.Property(d => d.IsActive).IsRequired();
        builder.Property(d => d.Status).HasConversion<int>().IsRequired();

        builder.HasIndex(d => d.LicenseNumber).IsUniqueWhenActive();
        builder.HasIndex(d => d.NationalId);
        builder.HasIndex(d => new { d.OperatorId, d.Status });
        builder.HasIndex(d => d.LicenseExpiryDate); // licence-expiry reminders

        builder.HasOne(d => d.Operator)
            .WithMany(o => o.Drivers)
            .HasForeignKey(d => d.OperatorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Optional login account. Restrict (not SetNull) to avoid multiple-cascade-path errors on SQL Server.
        builder.HasOne(d => d.User)
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Driver.Trips is configured from TripConfiguration.
    }
}
