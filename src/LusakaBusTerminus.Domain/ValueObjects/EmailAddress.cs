using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

public sealed class EmailAddress : ValueObject
{
    private static readonly Regex Pattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public string Value { get; }

    private EmailAddress(string value) => Value = value;

    public static EmailAddress Create(string? input)
    {
        Guard.Against(string.IsNullOrWhiteSpace(input), "Email is required.");

        var normalized = input!.Trim().ToLowerInvariant();
        Guard.Against(normalized.Length > 254 || !Pattern.IsMatch(normalized), "Email address is not valid.");

        return new EmailAddress(normalized);
    }

    public static EmailAddress? CreateOrNull(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : Create(input);

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
