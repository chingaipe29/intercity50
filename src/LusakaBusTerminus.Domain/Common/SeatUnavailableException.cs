namespace LusakaBusTerminus.Domain.Common;

/// <summary>Raised when requested seats are taken. The API can map this to 409 Conflict.</summary>
public sealed class SeatUnavailableException : DomainException
{
    public IReadOnlyList<string> SeatNumbers { get; }

    public SeatUnavailableException(IReadOnlyList<string> seatNumbers)
        : base($"Seat(s) not available: {string.Join(", ", seatNumbers)}.")
    {
        SeatNumbers = seatNumbers;
    }
}
