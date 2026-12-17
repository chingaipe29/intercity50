using LusakaBusTerminus.Domain.Entities;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface IDriverRepository : IRepository<Driver>
{
    Task<bool> LicenseNumberExistsAsync(string licenseNumber, CancellationToken ct = default);

    Task<bool> HasOverlappingTripAsync(Guid driverId, DateTime from, DateTime to,
        Guid? excludeTripId = null, CancellationToken ct = default);

    /// <summary>Drivers whose licence expires within the given days.</summary>
    Task<IReadOnlyList<Driver>> GetWithLicenseExpiringWithinAsync(int days, CancellationToken ct = default);
}

public interface IConductorRepository : IRepository<Conductor>
{
    Task<bool> HasOverlappingTripAsync(Guid conductorId, DateTime from, DateTime to,
        Guid? excludeTripId = null, CancellationToken ct = default);
}
