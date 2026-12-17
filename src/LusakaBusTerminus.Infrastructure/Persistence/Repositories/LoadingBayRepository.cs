using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Enums;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class LoadingBayRepository : Repository<LoadingBay>, ILoadingBayRepository
{
    public LoadingBayRepository(ApplicationDbContext context) : base(context) { }

    /// <summary>Loads only the active allocations overlapping the window, which is all LoadingBay.Allocate checks.</summary>
    public Task<LoadingBay?> GetWithAllocationsAsync(Guid bayId, DateTime from, DateTime? to,
        CancellationToken ct = default)
    {
        var end = to ?? DateTime.MaxValue; // open-ended allocation = "until released"

        return Set
            .Include(b => b.Allocations.Where(a =>
                (a.Status == BayAllocationStatus.Allocated || a.Status == BayAllocationStatus.InUse) &&
                a.AllocatedFrom < end &&
                (a.AllocatedTo == null || a.AllocatedTo > from)))
            .FirstOrDefaultAsync(b => b.Id == bayId, ct);
    }

    /// <summary>Loads all active allocations (Allocated / InUse). Finished ones are history and never needed to change a bay.</summary>
    public Task<LoadingBay?> GetWithAllocationsAsync(Guid bayId, CancellationToken ct = default) =>
        Set.Include(b => b.Allocations.Where(a =>
                a.Status == BayAllocationStatus.Allocated || a.Status == BayAllocationStatus.InUse))
           .FirstOrDefaultAsync(b => b.Id == bayId, ct);

    public Task<bool> BayNumberExistsAsync(string bayNumber, CancellationToken ct = default)
    {
        // The domain stores bay numbers trimmed and upper-case
        var normalized = bayNumber.Trim().ToUpperInvariant();
        return Set.AnyAsync(b => b.BayNumber == normalized, ct);
    }
}
