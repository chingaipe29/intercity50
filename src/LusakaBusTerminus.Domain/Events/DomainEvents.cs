using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Events;

public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}

public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}

// ---- Bookings & payments ----
public sealed record BookingCreatedEvent(Guid BookingId, Guid TripId, Guid UserId) : DomainEvent;
public sealed record BookingConfirmedEvent(Guid BookingId, Guid TripId, Guid UserId) : DomainEvent;
public sealed record BookingCancelledEvent(Guid BookingId, Guid TripId, Guid UserId, string Reason) : DomainEvent;
public sealed record PaymentCompletedEvent(Guid PaymentId, Guid BookingId, decimal Amount, string Currency) : DomainEvent;
public sealed record PaymentFailedEvent(Guid PaymentId, Guid BookingId) : DomainEvent;
public sealed record TicketValidatedEvent(Guid TicketId, Guid TripId, Guid ValidatedByUserId) : DomainEvent;

// ---- Trips ----
public sealed record TripScheduledEvent(Guid TripId, Guid RouteId, DateTime DepartureTime) : DomainEvent;
public sealed record TripStatusChangedEvent(Guid TripId, TripStatus From, TripStatus To) : DomainEvent;
public sealed record TripCancelledEvent(Guid TripId, string Reason) : DomainEvent;
public sealed record TripRescheduledEvent(Guid TripId, DateTime OldDeparture, DateTime NewDeparture) : DomainEvent;

// ---- Parcels ----
public sealed record ParcelStatusChangedEvent(Guid ParcelId, string TrackingNumber, ParcelStatus From, ParcelStatus To) : DomainEvent;

// ---- Operators ----
public sealed record OperatorApprovedEvent(Guid OperatorId, Guid ApprovedByUserId) : DomainEvent;
