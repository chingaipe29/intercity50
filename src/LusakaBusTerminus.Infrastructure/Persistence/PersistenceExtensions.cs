using System.Linq.Expressions;
using LusakaBusTerminus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LusakaBusTerminus.Infrastructure.Persistence;

public static class PersistenceConstants
{
    /// <summary>
    /// SQL for "row is not soft-deleted", used on unique indexes so a soft-deleted row
    /// does not block re-use of its email, plate, etc.
    /// This is SQL Server syntax. PostgreSQL: "\"IsDeleted\" = false". SQLite: "\"IsDeleted\" = 0".
    /// It lives in one place so switching provider is a one-line change.
    /// </summary>
    public const string NotDeletedFilter = "[IsDeleted] = 0";

    public const string RowVersionProperty = "RowVersion";
}

public static class PersistenceExtensions
{
    /// <summary>Unique among rows that are not soft-deleted.</summary>
    public static IndexBuilder<T> IsUniqueWhenActive<T>(this IndexBuilder<T> index) where T : class =>
        index.IsUnique().HasFilter(PersistenceConstants.NotDeletedFilter);

    /// <summary>
    /// Maps Money as a complex type stored in two columns: {columnName} (decimal 18,2) and {columnName}Currency (char 3).
    /// Money is never flattened inside the domain; the column names are purely a database concern.
    /// </summary>
    public static EntityTypeBuilder<T> ConfigureMoney<T>(
        this EntityTypeBuilder<T> builder,
        Expression<Func<T, Money>> property,
        string columnName) where T : class
    {
        return builder.ComplexProperty(property, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName(columnName)
                .HasPrecision(18, 2)
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName(columnName + "Currency")
                .HasMaxLength(3)
                .IsFixedLength()
                .IsRequired();
        });
    }

    /// <summary>
    /// Adds a database-managed concurrency token as a SHADOW property, so the domain stays free of persistence fields.
    /// SQL Server generates a new value on every update. On PostgreSQL map the "xmin" system column instead;
    /// SQLite has no native row version.
    /// A conflicting save throws DbUpdateConcurrencyException, which the Application layer should handle (usually: reload and retry).
    /// </summary>
    public static EntityTypeBuilder<T> AddRowVersion<T>(this EntityTypeBuilder<T> builder) where T : class
    {
        builder.Property<byte[]>(PersistenceConstants.RowVersionProperty).IsRowVersion();
        return builder;
    }
}
