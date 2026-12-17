using System.Text.RegularExpressions;
using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

public enum MobileNetwork { Unknown, Mtn, Airtel, Zamtel }

/// <summary>
/// Always stored in E.164 (+260977123456). Accepts 0977123456, 977123456, 260977123456, +260 97 712 3456, 00260...
/// Non-Zambian numbers are accepted in international format so passengers from neighbouring countries can book.
/// </summary>
public sealed class PhoneNumber : ValueObject
{
    private static readonly Regex E164 = new(@"^\+[1-9]\d{7,14}$", RegexOptions.Compiled);
    // Zambian national number: 9 digits. Mobile starts with 7 or 9, landlines with 2 (e.g. Lusaka 21x).
    private static readonly Regex ZambianNational = new(@"^[279]\d{8}$", RegexOptions.Compiled);

    public string Value { get; }

    private PhoneNumber(string value) => Value = value;

    public static PhoneNumber Create(string? input)
    {
        Guard.Against(string.IsNullOrWhiteSpace(input), "Phone number is required.");

        var cleaned = Regex.Replace(input!, @"[\s\-\(\)\.]", "");

        if (cleaned.StartsWith("00")) cleaned = "+" + cleaned[2..];
        else if (cleaned.StartsWith("260")) cleaned = "+" + cleaned;
        else if (cleaned.StartsWith('0') && cleaned.Length == 10) cleaned = "+260" + cleaned[1..];
        else if (!cleaned.StartsWith('+') && cleaned.Length == 9) cleaned = "+260" + cleaned;

        Guard.Against(!E164.IsMatch(cleaned), "Phone number is not valid. Use e.g. 0977123456 or +260977123456.");

        if (cleaned.StartsWith("+260"))
            Guard.Against(!ZambianNational.IsMatch(cleaned[4..]), "Zambian phone number is not valid.");

        return new PhoneNumber(cleaned);
    }

    public bool IsZambian => Value.StartsWith("+260");

    private string NationalNumber => Value[4..];

    public MobileNetwork Network
    {
        get
        {
            if (!IsZambian) return MobileNetwork.Unknown;
            return NationalNumber[..2] switch
            {
                "96" or "76" => MobileNetwork.Mtn,
                "97" or "77" => MobileNetwork.Airtel,
                "95" or "75" => MobileNetwork.Zamtel,
                _ => MobileNetwork.Unknown
            };
        }
    }

    /// <summary>0977 123 456 for Zambian numbers, E.164 otherwise.</summary>
    public string ToLocalFormat() =>
        IsZambian ? $"0{NationalNumber[..2]}{NationalNumber[2..5]}{NationalNumber[5..]}".Insert(7, " ").Insert(4, " ") : Value;

    protected override IEnumerable<object?> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
