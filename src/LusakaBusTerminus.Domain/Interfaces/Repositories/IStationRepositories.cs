using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.ValueObjects;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface ILoadingBayRepository : IRepository<LoadingBay>
{
    /// <summary>Bay with the allocations that overlap the window loaded, which LoadingBay.Allocate needs.</summary>
    Task<LoadingBay?> GetWithAllocationsAsync(Guid bayId, DateTime from, DateTime? to, CancellationToken ct = default);

    /// <summary>Bay with all allocations loaded (start/release/cancel by allocation id).</summary>
    Task<LoadingBay?> GetWithAllocationsAsync(Guid bayId, CancellationToken ct = default);

    Task<bool> BayNumberExistsAsync(string bayNumber, CancellationToken ct = default);
}

public interface IParcelRepository : IRepository<Parcel>
{
    /// <summary>Parcel with StatusHistory loaded.</summary>
    Task<Parcel?> GetByTrackingNumberAsync(TrackingNumber trackingNumber, CancellationToken ct = default);
}

public interface INotificationRepository : IRepository<Notification>
{
    /// <summary>Notifications not yet sent, for the delivery job.</summary>
    Task<IReadOnlyList<Notification>> GetUnsentAsync(int batchSize = 100, CancellationToken ct = default);
}
