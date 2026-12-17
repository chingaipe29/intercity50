using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class DriverRepository : Repository<Driver>, IDriverRepository
{
    public DriverRepository(ApplicationDbContext context) : base(context) { }

    public Task<bool> LicenseNumberExistsAsync(string licenseNumber, CancellationToken ct = default)
    {
        // The domain stores licence numbers trimmed and upper-case
        var normalized = licenseNumber.Trim().ToUpperInvariant();
        return Set.AnyAsync(d => d.LicenseNumber == normalized, ct);
    }

    public Task<bool> HasOverlappingTripAsync(Guid driverId, DateTime from, DateTime to,
        Guid? excludeTripId = null, CancellationToken ct = default) =>
        Context.Trips.AnyAsync(t =>
            t.DriverId == driverId &&
            t.Status != TripStatus.Cancelled &&
            (excludeTripId == null || t.Id != excludeTripId) &&
            t.DepartureTime < to &&
            t.EstimatedArrivalTime > from, ct);

    /// <summary>Includes drivers whose licence has already expired.</summary>
    public async Task<IReadOnlyList<Driver>> GetWithLicenseExpiringWithinAsync(int days, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.Date.AddDays(days);
        return await Set
            .Where(d => d.IsActive && d.LicenseExpiryDate <= cutoff)
            .OrderBy(d => d.LicenseExpiryDate)
            .ToListAsync(ct);
    }
}
