using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>"1", "14", "12C". Number part 1-999 with an optional letter.</summary>
public sealed class SeatNumber : ValueObject, IComparable<SeatNumber>
{
    private static readonly Regex Pattern = new(@"^([1-9]\d{0,2})([A-Z]?)$", RegexOptions.Compiled);

    public string Value { get; }

    private SeatNumber(string value) => Value = value;

    public static SeatNumber Create(string? input)
    {
        Guard.Against(string.IsNullOrWhiteSpace(input), "Seat number is required.");

        var normalized = input!.Trim().ToUpperInvariant();
        Guard.Against(!Pattern.IsMatch(normalized), $"'{input}' is not a valid seat number.");

        return new SeatNumber(normalized);
    }

    public static SeatNumber Create(int number) => Create(number.ToString());

    public int Number => int.Parse(Pattern.Match(Value).Groups[1].Value);

    public int CompareTo(SeatNumber? other)
    {
        if (other is null) return 1;
        var byNumber = Number.CompareTo(other.Number);
        return byNumber != 0 ? byNumber : string.CompareOrdinal(Value, other.Value);
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
