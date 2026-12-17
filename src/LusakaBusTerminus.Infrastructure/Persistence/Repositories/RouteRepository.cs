using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class RouteRepository : Repository<Route>, IRouteRepository
{
    public RouteRepository(ApplicationDbContext context) : base(context) { }

    public Task<bool> ExistsAsync(string origin, string destination,
        string? originTerminal = null, string? destinationTerminal = null, CancellationToken ct = default)
    {
        // The domain stores these trimmed; blank terminals are stored as null
        var o = origin.Trim();
        var d = destination.Trim();
        var ot = string.IsNullOrWhiteSpace(originTerminal) ? null : originTerminal.Trim();
        var dt = string.IsNullOrWhiteSpace(destinationTerminal) ? null : destinationTerminal.Trim();

        return Set.AnyAsync(r =>
            r.Origin == o && r.Destination == d &&
            r.OriginTerminal == ot && r.DestinationTerminal == dt, ct);
    }
}
