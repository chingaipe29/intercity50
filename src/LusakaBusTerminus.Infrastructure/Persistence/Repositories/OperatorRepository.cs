using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

public sealed class OperatorRepository : Repository<Operator>, IOperatorRepository
{
    public OperatorRepository(ApplicationDbContext context) : base(context) { }

    public Task<Operator?> GetByOwnerUserIdAsync(Guid ownerUserId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(o => o.OwnerUserId == ownerUserId, ct);

    public Task<bool> RegistrationNumberExistsAsync(string registrationNumber, CancellationToken ct = default)
    {
        // The domain stores registration numbers trimmed and upper-case
        var normalized = registrationNumber.Trim().ToUpperInvariant();
        return Set.AnyAsync(o => o.RegistrationNumber == normalized, ct);
    }

    public async Task<IReadOnlyList<Operator>> GetPendingApprovalAsync(CancellationToken ct = default) =>
        await Set.Where(o => !o.IsApproved).OrderBy(o => o.CreatedAt).ToListAsync(ct);
}
