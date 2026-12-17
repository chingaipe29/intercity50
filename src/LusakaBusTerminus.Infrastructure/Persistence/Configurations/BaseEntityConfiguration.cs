using LusakaBusTerminus.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence.Configurations;

/// <summary>
/// Everything every entity shares: table name, key, audit columns, soft-delete filter and
/// ignoring DomainEvents. Concrete configurations only describe what is specific to their entity.
/// </summary>
public abstract class BaseEntityConfiguration<T> : IEntityTypeConfiguration<T> where T : BaseEntity
{
    protected abstract string TableName { get; }

    protected abstract void ConfigureEntity(EntityTypeBuilder<T> builder);

    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.ToTable(TableName);

        builder.HasKey(e => e.Id);

        // IMPORTANT: ids are generated in the domain (Guid.NewGuid()). With ValueGeneratedNever, EF treats a new
        // child discovered through a tracked parent (e.g. bus.AddDocument) as Added. Without it EF would see a
        // non-empty key and assume the row already exists (Modified), and SaveChanges would fail.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.UpdatedAt);
        builder.Property(e => e.CreatedBy).HasMaxLength(100);
        builder.Property(e => e.UpdatedBy).HasMaxLength(100);
        builder.Property(e => e.IsDeleted).IsRequired();

        builder.Ignore(e => e.DomainEvents);

        builder.HasQueryFilter(e => !e.IsDeleted);

        ConfigureEntity(builder);
    }
}
