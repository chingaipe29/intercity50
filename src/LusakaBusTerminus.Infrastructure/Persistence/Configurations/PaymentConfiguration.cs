using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Child of Booking. The Booking relationship is declared in BookingConfiguration.</summary>
public sealed class PaymentConfiguration : BaseEntityConfiguration<Payment>
{
    protected override string TableName => "Payments";

    protected override void ConfigureEntity(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(p => p.BookingId).IsRequired();
        builder.Property(p => p.PaymentMethod).HasConversion<int>().IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();

        builder.ConfigureMoney(p => p.Amount, "Amount");

        builder.Property(p => p.ExternalTransactionId).HasMaxLength(100);
        builder.Property(p => p.ProviderResponse).HasMaxLength(4000);
        builder.Property(p => p.PaidAt);

        // Duplicate provider callbacks for the same payment can arrive together; the second one retries and is ignored
        // by the domain (idempotent MarkSuccessful).
        builder.AddRowVersion();

        // Webhook lookup by the provider's transaction id. Not unique: different providers may reuse ids.
        builder.HasIndex(p => p.ExternalTransactionId);

        // "Is a payment already in progress for this booking?"
        builder.HasIndex(p => new { p.BookingId, p.Status });
    }
}
