using LusakaBusTerminus.Domain.Entities;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

public interface IOperatorRepository : IRepository<Operator>
{
    Task<Operator?> GetByOwnerUserIdAsync(Guid ownerUserId, CancellationToken ct = default);
    Task<bool> RegistrationNumberExistsAsync(string registrationNumber, CancellationToken ct = default);
    Task<IReadOnlyList<Operator>> GetPendingApprovalAsync(CancellationToken ct = default);
}
