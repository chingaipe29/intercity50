using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Entities;

public class LoadingBay : BaseEntity, IAggregateRoot
{
    private readonly List<BayAllocation> _allocations = new();

    private LoadingBay() { }

    public string BayNumber { get; private set; } = null!;
    public string? Name { get; private set; }
    public BayStatus Status { get; private set; } = BayStatus.Available;
    public int? Capacity { get; private set; } // How many buses it can handle at once; null = 1
    public string? LocationDescription { get; private set; }

    public IReadOnlyCollection<BayAllocation> Allocations => _allocations.AsReadOnly();

    public int EffectiveCapacity => Capacity ?? 1;

    public static LoadingBay Create(string bayNumber, string? name = null, int? capacity = null,
        string? locationDescription = null)
    {
        Guard.Against(capacity is < 1, "Capacity must be at least 1.");
        return new LoadingBay
        {
            BayNumber = Guard.NotEmpty(bayNumber, "Bay number", 20).ToUpperInvariant(),
            Name = Guard.OptionalText(name, "Name", 100),
            Capacity = capacity,
            LocationDescription = Guard.OptionalText(locationDescription, "Location", 300)
        };
    }

    public void UpdateDetails(string? name, int? capacity, string? locationDescription)
    {
        Guard.Against(capacity is < 1, "Capacity must be at least 1.");
        Name = Guard.OptionalText(name, "Name", 100);
        Capacity = capacity;
        LocationDescription = Guard.OptionalText(locationDescription, "Location", 300);
    }

    /// <summary>
    /// Reserves this bay for a trip. Allocations must be loaded (at least those overlapping the window).
    /// A null <paramref name="to"/> means "until released".
    /// </summary>
    public BayAllocation Allocate(Trip trip, DateTime from, DateTime? to = null)
    {
        Guard.Against(Status is BayStatus.Maintenance or BayStatus.Closed, $"Bay {BayNumber} is {Status}.");
        Guard.Against(to is not null && to <= from, "Allocation end must be after its start.");
        Guard.Against(trip.Status is not (TripStatus.Scheduled or TripStatus.Boarding),
            "Bays can only be allocated to scheduled or boarding trips.");
        Guard.Against(_allocations.Any(a => a.IsActive && a.TripId == trip.Id),
            $"Trip is already allocated to bay {BayNumber}.");

        var overlapping = _allocations.Count(a => a.IsActive && a.Overlaps(from, to));
        Guard.Against(overlapping >= EffectiveCapacity, $"Bay {BayNumber} is fully allocated for that time.");

        var allocation = BayAllocation.Create(this, trip, from, to);
        _allocations.Add(allocation);
        return allocation;
    }

    public void StartUsing(Guid allocationId)
    {
        Guard.Against(Status is BayStatus.Maintenance or BayStatus.Closed, $"Bay {BayNumber} is {Status}.");
        Find(allocationId).StartUse();
        RefreshOccupancy();
    }

    public void Release(Guid allocationId, DateTime? now = null)
    {
        Find(allocationId).Release(now ?? DateTime.UtcNow);
        RefreshOccupancy();
    }

    public void CancelAllocation(Guid allocationId)
    {
        Find(allocationId).Cancel();
        RefreshOccupancy();
    }

    public void PutIntoMaintenance()
    {
        Guard.Against(_allocations.Any(a => a.Status == BayAllocationStatus.InUse),
            "A bus is using this bay right now.");
        Status = BayStatus.Maintenance;
    }

    public void Close()
    {
        Guard.Against(_allocations.Any(a => a.Status == BayAllocationStatus.InUse),
            "A bus is using this bay right now.");
        Status = BayStatus.Closed;
    }

    public void Reopen()
    {
        Guard.Against(Status is not (BayStatus.Maintenance or BayStatus.Closed), "Bay is already open.");
        Status = BayStatus.Available;
        RefreshOccupancy();
    }

    private void RefreshOccupancy()
    {
        if (Status is BayStatus.Maintenance or BayStatus.Closed) return;
        Status = _allocations.Any(a => a.Status == BayAllocationStatus.InUse)
            ? BayStatus.Occupied
            : BayStatus.Available;
    }

    private BayAllocation Find(Guid allocationId) =>
        _allocations.FirstOrDefault(a => a.Id == allocationId)
            ?? throw new DomainException("Allocation not found on this bay.");
}
