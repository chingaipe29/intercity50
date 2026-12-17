using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>PCL-20251204-K7M2QX</summary>
public sealed class TrackingNumber : ValueObject
{
    private static readonly Regex Pattern = new(@"^PCL-\d{8}-[A-Z0-9]{6}$", RegexOptions.Compiled);

    public string Value { get; }

    private TrackingNumber(string value) => Value = value;

    public static TrackingNumber Generate(DateTime? utcNow = null) =>
        new(ReferenceGenerator.Generate("PCL", utcNow ?? DateTime.UtcNow));

    public static TrackingNumber Create(string? input)
    {
        var normalized = (input ?? string.Empty).Trim().ToUpperInvariant();
        Guard.Against(!Pattern.IsMatch(normalized), "Tracking number is not valid.");
        return new TrackingNumber(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
