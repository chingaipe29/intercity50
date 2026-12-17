using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class OperatorConfiguration : BaseEntityConfiguration<Operator>
{
    protected override string TableName => "Operators";

    protected override void ConfigureEntity(EntityTypeBuilder<Operator> builder)
    {
        builder.Property(o => o.CompanyName).IsRequired().HasMaxLength(200);
        builder.Property(o => o.TradingName).HasMaxLength(200);
        builder.Property(o => o.RegistrationNumber).IsRequired().HasMaxLength(50);
        builder.Property(o => o.ContactPerson).IsRequired().HasMaxLength(150);

        builder.Property(o => o.Phone)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(o => o.Email)
            .HasConversion<EmailAddressConverter>()
            .IsRequired()
            .HasMaxLength(254);

        builder.Property(o => o.Address).HasMaxLength(300);
        builder.Property(o => o.IsApproved).IsRequired();
        builder.Property(o => o.ApprovedAt);
        builder.Property(o => o.ApprovedByUserId);

        builder.HasIndex(o => o.RegistrationNumber).IsUniqueWhenActive();

        // "Pending approval" list for admins
        builder.HasIndex(o => o.IsApproved);

        // One operator profile per owner account (HasOne/WithOne also creates a unique index on OwnerUserId).
        builder.HasOne(o => o.OwnerUser)
            .WithOne(u => u.Operator)
            .HasForeignKey<Operator>(o => o.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Admin who approved the operator (no navigation property; FK only)
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(o => o.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Operator.Buses / Drivers / Conductors / Trips are configured from the dependent side
        // (BusConfiguration, DriverConfiguration, ConductorConfiguration, TripConfiguration).
    }
}
