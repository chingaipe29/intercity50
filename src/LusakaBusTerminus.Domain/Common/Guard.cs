namespace LusakaBusTerminus.Domain.Common;

internal static class Guard
{
    public static string NotEmpty(string? value, string name, int maxLength = 200)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{name} is required.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{name} cannot be longer than {maxLength} characters.");

        return trimmed;
    }

    public static string? OptionalText(string? value, string name, int maxLength = 500)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return NotEmpty(value, name, maxLength);
    }

    public static void Against(bool condition, string message)
    {
        if (condition) throw new DomainException(message);
    }

    public static Guid NotEmptyGuid(Guid value, string name)
    {
        if (value == Guid.Empty) throw new DomainException($"{name} is required.");
        return value;
    }
}
