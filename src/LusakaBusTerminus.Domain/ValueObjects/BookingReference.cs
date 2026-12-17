using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>LUS-20251204-K7M2QX</summary>
public sealed class BookingReference : ValueObject
{
    private static readonly Regex Pattern = new(@"^LUS-\d{8}-[A-Z0-9]{6}$", RegexOptions.Compiled);

    public string Value { get; }

    private BookingReference(string value) => Value = value;

    public static BookingReference Generate(DateTime? utcNow = null) =>
        new(ReferenceGenerator.Generate("LUS", utcNow ?? DateTime.UtcNow));

    public static BookingReference Create(string? input)
    {
        var normalized = (input ?? string.Empty).Trim().ToUpperInvariant();
        Guard.Against(!Pattern.IsMatch(normalized), "Booking reference is not valid.");
        return new BookingReference(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
