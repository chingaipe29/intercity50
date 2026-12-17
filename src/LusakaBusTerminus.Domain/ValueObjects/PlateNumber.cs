using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>Vehicle registration such as "BAE 1234". Normalised to upper-case with a single space.</summary>
public sealed class PlateNumber : ValueObject
{
    // 2-3 letters followed by 3-4 digits. Loosen this if you need to support older/other formats.
    private static readonly Regex Pattern = new(@"^([A-Z]{2,3})(\d{3,4})$", RegexOptions.Compiled);

    public string Value { get; }

    private PlateNumber(string value) => Value = value;

    public static PlateNumber Create(string? input)
    {
        Guard.Against(string.IsNullOrWhiteSpace(input), "Registration number is required.");

        var compact = Regex.Replace(input!.ToUpperInvariant(), @"[\s\-]", "");
        var match = Pattern.Match(compact);
        Guard.Against(!match.Success, "Registration number must look like 'BAE 1234'.");

        return new PlateNumber($"{match.Groups[1].Value} {match.Groups[2].Value}");
    }

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
