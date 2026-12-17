using LusakaBusTerminus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>Child of Bus. The relationship is declared in BusConfiguration.</summary>
public sealed class BusDocumentConfiguration : BaseEntityConfiguration<BusDocument>
{
    protected override string TableName => "BusDocuments";

    protected override void ConfigureEntity(EntityTypeBuilder<BusDocument> builder)
    {
        builder.Property(d => d.BusId).IsRequired();
        builder.Property(d => d.Type).HasConversion<int>().IsRequired();
        builder.Property(d => d.DocumentNumber).IsRequired().HasMaxLength(100);
        builder.Property(d => d.IssueDate).IsRequired();
        builder.Property(d => d.ExpiryDate).IsRequired();
        builder.Property(d => d.FileUrl).HasMaxLength(500);

        builder.Ignore(d => d.IsValid);

        // "Latest valid document of type X for bus Y" (Bus.GetValidDocument)
        builder.HasIndex(d => new { d.BusId, d.Type, d.ExpiryDate });

        // Compliance job: documents about to expire
        builder.HasIndex(d => d.ExpiryDate);
    }
}
