namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>Input for creating a booking: one entry per seat. IdentityDocument can be an NRC or passport number.</summary>
public sealed record PassengerDetails(
    string FullName,
    SeatNumber Seat,
    PhoneNumber? Phone = null,
    string? IdentityDocument = null);
