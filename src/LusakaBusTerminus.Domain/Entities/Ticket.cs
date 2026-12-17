using System.Security.Cryptography;
using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class Ticket : BaseEntity
{
    private Ticket() { }

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    public Guid TripId { get; private set; }
    public Trip Trip { get; private set; } = null!;

    public SeatNumber SeatNumber { get; private set; } = null!;
    public string PassengerName { get; private set; } = null!;
    public PhoneNumber? PassengerPhone { get; private set; }
    public string? NationalId { get; private set; } // NRC or passport number (foreign passengers)

    public string QRCodeData { get; private set; } = null!; // Random token; needs a unique index
    public string? QRCodeImageUrl { get; private set; }

    public bool IsValidated { get; private set; }
    public DateTime? ValidatedAt { get; private set; }
    public Guid? ValidatedByUserId { get; private set; }

    internal static Ticket Issue(Booking booking, Trip trip, PassengerDetails passenger)
    {
        return new Ticket
        {
            BookingId = booking.Id,
            Booking = booking,
            TripId = trip.Id,
            Trip = trip,
            SeatNumber = passenger.Seat,
            PassengerName = Guard.NotEmpty(passenger.FullName, "Passenger name", 150),
            PassengerPhone = passenger.Phone,
            NationalId = Guard.OptionalText(passenger.IdentityDocument, "Identity document", 50),
            QRCodeData = Convert.ToHexString(RandomNumberGenerator.GetBytes(16))
        };
    }

    public void SetQrImage(string url) =>
        QRCodeImageUrl = Guard.NotEmpty(url, "QR image URL", 500);

    /// <summary>Conductor/staff scans the ticket at boarding. Needs Booking and Trip loaded.</summary>
    public void Validate(Guid validatedByUserId, DateTime? now = null)
    {
        Guard.NotEmptyGuid(validatedByUserId, "Validator");
        Guard.Against(IsValidated, $"Ticket for seat {SeatNumber} has already been used.");
        Guard.Against(Booking.Status != BookingStatus.Confirmed, "This ticket's booking is not confirmed.");
        Guard.Against(Trip.Status != TripStatus.Boarding, "Tickets can only be validated while the trip is boarding.");

        IsValidated = true;
        ValidatedAt = now ?? DateTime.UtcNow;
        ValidatedByUserId = validatedByUserId;
        Raise(new TicketValidatedEvent(Id, TripId, validatedByUserId));
    }
}
