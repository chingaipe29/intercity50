using LusakaBusTerminus.Domain.Common;

namespace LusakaBusTerminus.Domain.Interfaces.Repositories;

/// <summary>
/// Minimal base for every aggregate repository. There is no Update (EF tracks changes) and no Delete
/// (entities soft-delete themselves via SoftDelete()).
/// Each concrete repository adds the "load shape" methods its behavior code needs.
/// </summary>
public interface IRepository<T> where T : BaseEntity, IAggregateRoot
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
}
