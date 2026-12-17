using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class ConductorRepository : Repository<Conductor>, IConductorRepository
{
    public ConductorRepository(ApplicationDbContext context) : base(context) { }

    public Task<bool> HasOverlappingTripAsync(Guid conductorId, DateTime from, DateTime to,
        Guid? excludeTripId = null, CancellationToken ct = default) =>
        Context.Trips.AnyAsync(t =>
            t.ConductorId == conductorId &&
            t.Status != TripStatus.Cancelled &&
            (excludeTripId == null || t.Id != excludeTripId) &&
            t.DepartureTime < to &&
            t.EstimatedArrivalTime > from, ct);
}
