using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository : Repository<Notification>, INotificationRepository
{
    public NotificationRepository(ApplicationDbContext context) : base(context) { }

    /// <summary>Most urgent first, then oldest first.</summary>
    public async Task<IReadOnlyList<Notification>> GetUnsentAsync(int batchSize = 100, CancellationToken ct = default) =>
        await Set.Where(n => !n.IsSent)
                 .OrderByDescending(n => n.Priority)
                 .ThenBy(n => n.CreatedAt)
                 .Take(batchSize)
                 .ToListAsync(ct);
}
