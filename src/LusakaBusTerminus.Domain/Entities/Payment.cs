using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Payment : BaseEntity
{
    private Payment() { }

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    public PaymentMethod PaymentMethod { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public Money Amount { get; private set; } = null!; // includes currency (ZMW by default)

    public string? ExternalTransactionId { get; private set; } // From mobile money provider
    public string? ProviderResponse { get; private set; }
    public DateTime? PaidAt { get; private set; }

    internal static Payment Create(Guid bookingId, PaymentMethod method, Money amount)
    {
        Guard.Against(amount.IsZero, "Payment amount must be greater than zero.");
        return new Payment { BookingId = bookingId, PaymentMethod = method, Amount = amount };
    }

    /// <summary>Returns false (and changes nothing) when the same success was already recorded.</summary>
    internal bool MarkSuccessful(string externalTransactionId, string? providerResponse)
    {
        var txId = Guard.NotEmpty(externalTransactionId, "Transaction id", 100);

        if (Status == PaymentStatus.Successful && ExternalTransactionId == txId)
            return false;

        Guard.Against(Status != PaymentStatus.Pending, $"A {Status} payment cannot be marked successful.");

        Status = PaymentStatus.Successful;
        ExternalTransactionId = txId;
        ProviderResponse = Guard.OptionalText(providerResponse, "Provider response", 4000);
        PaidAt = DateTime.UtcNow;
        return true;
    }

    internal bool MarkFailed(string? providerResponse)
    {
        if (Status == PaymentStatus.Failed) return false;
        Guard.Against(Status != PaymentStatus.Pending, $"A {Status} payment cannot be marked failed.");

        Status = PaymentStatus.Failed;
        ProviderResponse = Guard.OptionalText(providerResponse, "Provider response", 4000);
        return true;
    }

    internal void Refund()
    {
        Guard.Against(Status != PaymentStatus.Successful, "Only a successful payment can be refunded.");
        Status = PaymentStatus.Refunded;
    }
}
