using LusakaBusTerminus.Domain.Entities;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface ITripRepository : IRepository<Trip>
{
    /// <summary>Trip with Seats loaded. Required by Booking.Create, BlockSeat and ReleaseExpiredReservations.</summary>
    Task<Trip?> GetWithSeatsAsync(Guid tripId, CancellationToken ct = default);

    /// <summary>Trip with Bus (incl. Documents), Driver and Conductor loaded. Required by Reschedule, Depart and Arrive.</summary>
    Task<Trip?> GetWithCrewAndBusAsync(Guid tripId, CancellationToken ct = default);

    /// <summary>Trip with Seats, Bus, Driver and Conductor, for status changes that also touch seats.</summary>
    Task<Trip?> GetFullAsync(Guid tripId, CancellationToken ct = default);

    /// <summary>Trips (with Seats) that still hold lapsed unpaid reservations, for the cleanup job.</summary>
    Task<IReadOnlyList<Trip>> GetWithExpiredReservationsAsync(DateTime now, int batchSize = 50,
        CancellationToken ct = default);
}
