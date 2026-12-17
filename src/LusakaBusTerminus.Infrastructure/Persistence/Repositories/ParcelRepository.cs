using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using LusakaBusTerminus.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class ParcelRepository : Repository<Parcel>, IParcelRepository
{
    public ParcelRepository(ApplicationDbContext context) : base(context) { }

    public Task<Parcel?> GetByTrackingNumberAsync(TrackingNumber trackingNumber, CancellationToken ct = default) =>
        Set.Include(p => p.StatusHistory)
           .FirstOrDefaultAsync(p => p.TrackingNumber == trackingNumber, ct);
}
