using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface IBusRepository : IRepository<Bus>
{
    /// <summary>Bus with Documents loaded (needed by Trip.Schedule, Reschedule and Bus.IsRoadworthy).</summary>
    Task<Bus?> GetWithDocumentsAsync(Guid busId, CancellationToken ct = default);

    Task<bool> RegistrationExistsAsync(PlateNumber registration, CancellationToken ct = default);

    /// <summary>True if the bus is on another non-cancelled trip overlapping the window.</summary>
    Task<bool> HasOverlappingTripAsync(Guid busId, DateTime from, DateTime to,
        Guid? excludeTripId = null, CancellationToken ct = default);

    /// <summary>Buses with a required document expiring within the given days, for compliance reminders.</summary>
    Task<IReadOnlyList<Bus>> GetWithDocumentsExpiringWithinAsync(int days, CancellationToken ct = default);
}
