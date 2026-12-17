namespace LusakaBusTerminus.Domain.Common;

/// <summary>
/// Marker for aggregate roots. Repositories are constrained to this, so child entities
/// (TripSeat, Ticket, Payment, BusDocument, BayAllocation, ParcelStatusHistory, RefreshToken)
/// can only be reached and changed through their root.
/// </summary>
public interface IAggregateRoot { }
