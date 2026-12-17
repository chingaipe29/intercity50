using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Entities;

public class TripSeat : BaseEntity
{
    private TripSeat() { }

    public Guid TripId { get; private set; }
    public Trip Trip { get; private set; } = null!;

    public SeatNumber SeatNumber { get; private set; } = null!;
    public SeatStatus Status { get; private set; } = SeatStatus.Available;
    public Guid? BookingId { get; private set; }
    public Booking? Booking { get; private set; }

    /// <summary>NEW FIELD: when a Reserved seat's hold lapses (unpaid bookings must not block seats forever).</summary>
    public DateTime? ReservedUntil { get; private set; }

    internal static TripSeat Create(Guid tripId, SeatNumber seatNumber) =>
        new() { TripId = tripId, SeatNumber = seatNumber };

    internal bool IsReservationExpired(DateTime now) =>
        Status == SeatStatus.Reserved && ReservedUntil is not null && ReservedUntil <= now;

    internal void Reserve(Guid bookingId, DateTime holdUntil)
    {
        Guard.Against(Status != SeatStatus.Available, $"Seat {SeatNumber} is not available.");
        Status = SeatStatus.Reserved;
        BookingId = bookingId;
        ReservedUntil = holdUntil;
    }

    internal void Book(Guid bookingId)
    {
        Guard.Against(Status != SeatStatus.Reserved || BookingId != bookingId,
            $"Seat {SeatNumber} is no longer held for this booking.");
        Status = SeatStatus.Booked;
        ReservedUntil = null;
    }

    internal void Release()
    {
        Guard.Against(Status == SeatStatus.Blocked, $"Seat {SeatNumber} is blocked, not booked.");
        Status = SeatStatus.Available;
        BookingId = null;
        ReservedUntil = null;
    }

    internal void Block()
    {
        Guard.Against(Status != SeatStatus.Available, $"Seat {SeatNumber} is {Status} and cannot be blocked.");
        Status = SeatStatus.Blocked;
    }

    internal void Unblock()
    {
        Guard.Against(Status != SeatStatus.Blocked, $"Seat {SeatNumber} is not blocked.");
        Status = SeatStatus.Available;
    }
}
