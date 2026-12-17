using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : BaseEntityConfiguration<Notification>
{
    protected override string TableName => "Notifications";

    protected override void ConfigureEntity(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(n => n.UserId).IsRequired();
        builder.Property(n => n.Title).IsRequired().HasMaxLength(150);
        builder.Property(n => n.Message).IsRequired().HasMaxLength(1000);

        builder.Property(n => n.Type).HasConversion<int>().IsRequired();
        builder.Property(n => n.Priority).HasConversion<int>().IsRequired();

        // [Flags] enum stored as one integer (InApp = 1, Push = 2, Sms = 4, Email = 8, combinations add up)
        builder.Property(n => n.Channels).HasConversion<int>().IsRequired();

        builder.Property(n => n.ReferenceId);
        builder.Property(n => n.ReferenceType).HasMaxLength(50);

        builder.Property(n => n.IsRead).IsRequired();
        builder.Property(n => n.ReadAt);
        builder.Property(n => n.IsSent).IsRequired();
        builder.Property(n => n.SentAt);

        builder.Property(n => n.Metadata); // JSON text, unlimited length

        // ---- Indexes ----
        builder.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt }); // inbox and unread badge
        builder.HasIndex(n => new { n.IsSent, n.Priority, n.CreatedAt }); // delivery job
        builder.HasIndex(n => new { n.ReferenceType, n.ReferenceId });    // "notifications about booking X"

        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
