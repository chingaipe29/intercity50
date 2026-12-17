using LusakaBusTerminus.Domain.Entities;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface IRouteRepository : IRepository<Route>
{
    Task<bool> ExistsAsync(string origin, string destination,
        string? originTerminal = null, string? destinationTerminal = null, CancellationToken ct = default);
}
