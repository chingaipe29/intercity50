using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Booking : BaseEntity, IAggregateRoot
{
    public const int MaxPassengersPerBooking = 10;
    public const int DefaultHoldMinutes = 15;

    private readonly List<Ticket> _tickets = new();
    private readonly List<Payment> _payments = new();

    private Booking() { }

    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;

    public Guid TripId { get; private set; }
    public Trip Trip { get; private set; } = null!;

    public BookingReference BookingReference { get; private set; } = null!;
    public Money TotalAmount { get; private set; } = null!;
    public BookingStatus Status { get; private set; } = BookingStatus.Pending;

    public PhoneNumber ContactPhone { get; private set; } = null!;
    public EmailAddress? ContactEmail { get; private set; }

    /// <summary>NEW FIELD: end of the payment window while Pending. Null once confirmed or cancelled.</summary>
    public DateTime? ExpiresAt { get; private set; }

    public IReadOnlyCollection<Ticket> Tickets => _tickets.AsReadOnly();
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    // ---- Derived money state ----

    public Money PaidAmount => _payments
        .Where(p => p.Status == PaymentStatus.Successful)
        .Aggregate(Money.Zero(TotalAmount.Currency), (sum, p) => sum + p.Amount);

    public Money OutstandingAmount => PaidAmount >= TotalAmount
        ? Money.Zero(TotalAmount.Currency)
        : TotalAmount - PaidAmount;

    /// <summary>True when money was taken for a booking that ended up cancelled (e.g. a late mobile-money callback).</summary>
    public bool RefundDue => Status == BookingStatus.Cancelled && !PaidAmount.IsZero;

    // ======================= Creation =======================

    /// <summary>
    /// Holds the requested seats (Trip.Seats must be loaded) and creates one ticket per passenger.
    /// The booking stays Pending until fully paid or until <see cref="ExpiresAt"/> passes.
    /// </summary>
    public static Booking Create(Guid userId, Trip trip, IReadOnlyList<PassengerDetails> passengers,
        PhoneNumber contactPhone, EmailAddress? contactEmail = null, int holdMinutes = DefaultHoldMinutes)
    {
        Guard.NotEmptyGuid(userId, "User");
        Guard.Against(passengers.Count == 0, "Add at least one passenger.");
        Guard.Against(passengers.Count > MaxPassengersPerBooking,
            $"A booking can have at most {MaxPassengersPerBooking} passengers.");
        Guard.Against(holdMinutes <= 0, "Hold time must be positive.");

        var booking = new Booking
        {
            UserId = userId,
            TripId = trip.Id,
            Trip = trip,
            BookingReference = BookingReference.Generate(),
            ContactPhone = contactPhone,
            ContactEmail = contactEmail,
            ExpiresAt = DateTime.UtcNow.AddMinutes(holdMinutes),
            TotalAmount = trip.BasePrice * passengers.Count
        };

        // Throws if any seat is taken; nothing is held in that case because the check runs first.
        trip.ReserveSeats(booking.Id, passengers.Select(p => p.Seat), booking.ExpiresAt!.Value);

        foreach (var passenger in passengers)
            booking._tickets.Add(Ticket.Issue(booking, trip, passenger));

        booking.Raise(new BookingCreatedEvent(booking.Id, trip.Id, userId));
        return booking;
    }

    // ======================= Payments =======================

    /// <summary>Starts a payment for whatever is still owed. One payment can be in flight at a time.</summary>
    public Payment InitiatePayment(PaymentMethod method)
    {
        Guard.Against(Status != BookingStatus.Pending, $"Cannot pay for a {Status} booking.");
        Guard.Against(IsHoldExpired(), "The payment window for this booking has expired.");
        Guard.Against(OutstandingAmount.IsZero, "This booking is already fully paid.");
        Guard.Against(_payments.Any(p => p.Status == PaymentStatus.Pending),
            "A payment is already in progress for this booking.");

        var payment = Payment.Create(Id, method, OutstandingAmount);
        _payments.Add(payment);
        return payment;
    }

    /// <summary>
    /// Idempotent, so duplicate provider callbacks are harmless. Confirms the booking once it is fully paid.
    /// If the booking was already cancelled the payment is still recorded and <see cref="RefundDue"/> becomes true.
    /// </summary>
    public void RecordPaymentSuccess(Guid paymentId, string externalTransactionId, string? providerResponse = null)
    {
        var payment = FindPayment(paymentId);
        if (!payment.MarkSuccessful(externalTransactionId, providerResponse)) return;

        Raise(new PaymentCompletedEvent(payment.Id, Id, payment.Amount.Amount, payment.Amount.Currency));

        if (Status == BookingStatus.Pending && OutstandingAmount.IsZero)
            Confirm();
    }

    public void RecordPaymentFailure(Guid paymentId, string? providerResponse = null)
    {
        var payment = FindPayment(paymentId);
        if (!payment.MarkFailed(providerResponse)) return;
        Raise(new PaymentFailedEvent(payment.Id, Id));
    }

    // ======================= Lifecycle =======================

    /// <summary>
    /// operatorInitiated = true is used when the operator cancels the trip, which is allowed
    /// even though the trip itself is no longer Scheduled.
    /// </summary>
    public void Cancel(string reason, bool operatorInitiated = false)
    {
        var why = Guard.NotEmpty(reason, "Cancellation reason", 500);
        Guard.Against(Status is not (BookingStatus.Pending or BookingStatus.Confirmed),
            $"A {Status} booking cannot be cancelled.");
        Guard.Against(!operatorInitiated && Trip.Status is TripStatus.Departed or TripStatus.Arrived or TripStatus.Completed,
            "This trip has already departed, so the booking can no longer be cancelled.");

        Trip.ReleaseSeats(Id);
        Status = BookingStatus.Cancelled;
        ExpiresAt = null;
        Raise(new BookingCancelledEvent(Id, TripId, UserId, why));
    }

    /// <summary>For a background job: cancels an unpaid booking whose hold lapsed. Returns true if it expired.</summary>
    public bool Expire(DateTime? now = null)
    {
        if (Status != BookingStatus.Pending || !IsHoldExpired(now)) return false;

        Trip.ReleaseSeats(Id);
        Status = BookingStatus.Cancelled;
        ExpiresAt = null;
        Raise(new BookingCancelledEvent(Id, TripId, UserId, "Payment window expired"));
        return true;
    }

    public void Complete()
    {
        Guard.Against(Status != BookingStatus.Confirmed, "Only a confirmed booking can be completed.");
        Guard.Against(Trip.Status != TripStatus.Completed, "The trip has not been completed yet.");
        Status = BookingStatus.Completed;
    }

    /// <summary>Call after the money has actually gone back to the passenger. Refunds are all-or-nothing for now.</summary>
    public void MarkRefunded()
    {
        Guard.Against(Status != BookingStatus.Cancelled, "Only a cancelled booking can be refunded.");
        Guard.Against(PaidAmount.IsZero, "There is nothing to refund on this booking.");

        foreach (var payment in _payments.Where(p => p.Status == PaymentStatus.Successful))
            payment.Refund();

        Status = BookingStatus.Refunded;
    }

    // ======================= Helpers =======================

    private void Confirm()
    {
        Trip.ConfirmSeats(Id, _tickets.Select(t => t.SeatNumber));
        Status = BookingStatus.Confirmed;
        ExpiresAt = null;
        Raise(new BookingConfirmedEvent(Id, TripId, UserId));
    }

    private bool IsHoldExpired(DateTime? now = null) =>
        ExpiresAt is not null && ExpiresAt <= (now ?? DateTime.UtcNow);

    private Payment FindPayment(Guid paymentId) =>
        _payments.FirstOrDefault(p => p.Id == paymentId)
            ?? throw new DomainException("Payment not found on this booking.");
}
