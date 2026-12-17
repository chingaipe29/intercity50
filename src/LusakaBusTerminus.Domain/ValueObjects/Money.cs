using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.ValueObjects;

public sealed class Money : ValueObject, IComparable<Money>
{
    public const string DefaultCurrency = "ZMW";

    public decimal Amount { get; }
    public string Currency { get; }

    // Private so EF Core can bind it (ComplexProperty / OwnsOne); everything else goes through the factories.
    private Money(decimal amount, string currency)
    {
        Guard.Against(amount < 0, "Money cannot be negative.");
        Guard.Against(string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3,
            "Currency must be a 3-letter ISO code (e.g. ZMW).");

        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.Trim().ToUpperInvariant();
    }

    public static Money Of(decimal amount, string currency = DefaultCurrency) => new(amount, currency);
    public static Money Zmw(decimal amount) => new(amount, DefaultCurrency);
    public static Money Zero(string currency = DefaultCurrency) => new(0, currency);

    public bool IsZero => Amount == 0;

    public Money Add(Money other) { EnsureSameCurrency(other); return new(Amount + other.Amount, Currency); }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        Guard.Against(other.Amount > Amount, "Subtraction would result in a negative amount.");
        return new(Amount - other.Amount, Currency);
    }

    public Money Multiply(int quantity)
    {
        Guard.Against(quantity < 0, "Quantity cannot be negative.");
        return new(Amount * quantity, Currency);
    }

    /// <summary>e.g. Percentage(50) returns half of this amount.</summary>
    public Money Percentage(decimal percent)
    {
        Guard.Against(percent is < 0 or > 100, "Percentage must be between 0 and 100.");
        return new(Amount * percent / 100m, Currency);
    }

    public static Money operator +(Money a, Money b) => a.Add(b);
    public static Money operator -(Money a, Money b) => a.Subtract(b);
    public static Money operator *(Money a, int quantity) => a.Multiply(quantity);
    public static bool operator >(Money a, Money b) => a.CompareTo(b) > 0;
    public static bool operator <(Money a, Money b) => a.CompareTo(b) < 0;
    public static bool operator >=(Money a, Money b) => a.CompareTo(b) >= 0;
    public static bool operator <=(Money a, Money b) => a.CompareTo(b) <= 0;

    public int CompareTo(Money? other)
    {
        if (other is null) return 1;
        EnsureSameCurrency(other);
        return Amount.CompareTo(other.Amount);
    }

    private void EnsureSameCurrency(Money other) =>
        Guard.Against(Currency != other.Currency, $"Cannot combine {Currency} with {other.Currency}.");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Currency} {Amount:N2}";
}
