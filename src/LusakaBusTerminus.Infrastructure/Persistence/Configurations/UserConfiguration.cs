using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : BaseEntityConfiguration<User>
{
    protected override string TableName => "Users";

    protected override void ConfigureEntity(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.FullName).IsRequired().HasMaxLength(150);

        builder.Property(u => u.Email)
            .HasConversion<EmailAddressConverter>()
            .IsRequired()
            .HasMaxLength(254);

        // E.164 is at most 15 digits plus the leading '+'
        builder.Property(u => u.PhoneNumber)
            .HasConversion<PhoneNumberConverter>()
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);

        builder.Property(u => u.Role).HasConversion<int>().IsRequired();
        builder.Property(u => u.IsActive).IsRequired();
        builder.Property(u => u.EmailConfirmed).IsRequired();
        builder.Property(u => u.PhoneConfirmed).IsRequired();

        // Unique indexes (ignoring soft-deleted rows)
        builder.HasIndex(u => u.Email).IsUniqueWhenActive();
        builder.HasIndex(u => u.PhoneNumber).IsUniqueWhenActive();

        // Performance indexes
        builder.HasIndex(u => new { u.Role, u.IsActive });

        // RefreshTokens belong to the User aggregate: deleting a user removes their tokens.
        builder.HasMany(u => u.RefreshTokens)
            .WithOne(t => t.User)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // User.Bookings is configured from BookingConfiguration (Restrict: a user with bookings cannot be hard-deleted).
        // User.Operator is configured from OperatorConfiguration.
    }
}
