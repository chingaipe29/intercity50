using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>Zambian National Registration Card: 123456/12/1. Accepts the digits with or without slashes.</summary>
public sealed class NrcNumber : ValueObject
{
    private static readonly Regex Pattern = new(@"^\d{6}/\d{2}/\d$", RegexOptions.Compiled);

    public string Value { get; }

    private NrcNumber(string value) => Value = value;

    public static NrcNumber Create(string? input)
    {
        Guard.Against(string.IsNullOrWhiteSpace(input), "NRC number is required.");

        var compact = Regex.Replace(input!, @"[\s/\-]", "");
        Guard.Against(!Regex.IsMatch(compact, @"^\d{9}$"), "NRC must look like 123456/12/1.");

        var formatted = $"{compact[..6]}/{compact.Substring(6, 2)}/{compact[8]}";
        Guard.Against(!Pattern.IsMatch(formatted), "NRC must look like 123456/12/1.");

        return new NrcNumber(formatted);
    }

    public static NrcNumber? CreateOrNull(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : Create(input);

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
