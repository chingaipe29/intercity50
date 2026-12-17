using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Entities;

public class BayAllocation : BaseEntity
{
    private BayAllocation() { }

    public Guid TripId { get; private set; }
    public Trip Trip { get; private set; } = null!;

    public Guid LoadingBayId { get; private set; }
    public LoadingBay LoadingBay { get; private set; } = null!;

    public DateTime AllocatedFrom { get; private set; }
    public DateTime? AllocatedTo { get; private set; }
    public BayAllocationStatus Status { get; private set; } = BayAllocationStatus.Allocated;

    public bool IsActive => Status is BayAllocationStatus.Allocated or BayAllocationStatus.InUse;

    // Created through LoadingBay.Allocate so capacity and overlap rules are always checked.
    internal static BayAllocation Create(LoadingBay bay, Trip trip, DateTime from, DateTime? to) =>
        new()
        {
            LoadingBayId = bay.Id,
            LoadingBay = bay,
            TripId = trip.Id,
            Trip = trip,
            AllocatedFrom = from,
            AllocatedTo = to
        };

    /// <summary>Open-ended allocations (no end) are treated as running forever.</summary>
    internal bool Overlaps(DateTime from, DateTime? to)
    {
        var thisEnd = AllocatedTo ?? DateTime.MaxValue;
        var otherEnd = to ?? DateTime.MaxValue;
        return AllocatedFrom < otherEnd && from < thisEnd;
    }

    internal void StartUse()
    {
        Guard.Against(Status != BayAllocationStatus.Allocated, $"A {Status} allocation cannot be started.");
        Status = BayAllocationStatus.InUse;
    }

    internal void Release(DateTime now)
    {
        Guard.Against(Status != BayAllocationStatus.InUse, "Only an allocation in use can be released.");
        Status = BayAllocationStatus.Released;
        AllocatedTo = now;
    }

    internal void Cancel()
    {
        Guard.Against(Status != BayAllocationStatus.Allocated, "Only an allocation that has not started can be cancelled.");
        Status = BayAllocationStatus.Cancelled;
    }
}
