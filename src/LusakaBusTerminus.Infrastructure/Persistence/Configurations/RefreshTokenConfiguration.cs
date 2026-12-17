using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Child of User. Configured here for its columns; the relationship itself is declared in UserConfiguration.</summary>
public sealed class RefreshTokenConfiguration : BaseEntityConfiguration<RefreshToken>
{
    protected override string TableName => "RefreshTokens";

    protected override void ConfigureEntity(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(t => t.UserId).IsRequired();
        builder.Property(t => t.Token).IsRequired().HasMaxLength(500);
        builder.Property(t => t.ExpiresAt).IsRequired();
        builder.Property(t => t.RevokedAt);
        builder.Property(t => t.ReplacedByToken).HasMaxLength(500);
        builder.Property(t => t.ReasonRevoked).HasMaxLength(200);

        builder.Ignore(t => t.IsExpired);
        builder.Ignore(t => t.IsActive);

        // Token lookups on every refresh request
        builder.HasIndex(t => t.Token).IsUnique();

        // Cleanup job for expired tokens
        builder.HasIndex(t => t.ExpiresAt);
    }
}
