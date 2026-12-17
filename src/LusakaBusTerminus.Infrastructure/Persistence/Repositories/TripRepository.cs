using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class TripRepository : Repository<Trip>, ITripRepository
{
    public TripRepository(ApplicationDbContext context) : base(context) { }

    public Task<Trip?> GetWithSeatsAsync(Guid tripId, CancellationToken ct = default) =>
        Set.Include(t => t.Seats)
           .FirstOrDefaultAsync(t => t.Id == tripId, ct);

    public Task<Trip?> GetWithCrewAndBusAsync(Guid tripId, CancellationToken ct = default) =>
        Set.Include(t => t.Bus).ThenInclude(b => b.Documents)
           .Include(t => t.Driver)
           .Include(t => t.Conductor)
           .FirstOrDefaultAsync(t => t.Id == tripId, ct);

    // Two collections (Seats, Bus.Documents) in one query would multiply rows, so split it.
    public Task<Trip?> GetFullAsync(Guid tripId, CancellationToken ct = default) =>
        Set.Include(t => t.Seats)
           .Include(t => t.Bus).ThenInclude(b => b.Documents)
           .Include(t => t.Driver)
           .Include(t => t.Conductor)
           .AsSplitQuery()
           .FirstOrDefaultAsync(t => t.Id == tripId, ct);

    // Trip.ReleaseExpiredReservations needs every seat loaded, so all seats come with the trip.
    public async Task<IReadOnlyList<Trip>> GetWithExpiredReservationsAsync(DateTime now, int batchSize = 50,
        CancellationToken ct = default) =>
        await Set.Include(t => t.Seats)
                 .Where(t => t.Seats.Any(s => s.Status == SeatStatus.Reserved && s.ReservedUntil <= now))
                 .OrderBy(t => t.DepartureTime)
                 .Take(batchSize)
                 .AsSplitQuery()
                 .ToListAsync(ct);
}
