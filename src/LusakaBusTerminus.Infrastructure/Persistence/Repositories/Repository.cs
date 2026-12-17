using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence.Repositories;

/// <summary>Base for aggregate repositories. Repositories never call SaveChanges; IUnitOfWork does.</summary>
public abstract class Repository<T> : IRepository<T> where T : BaseEntity, IAggregateRoot
{
    protected Repository(ApplicationDbContext context) => Context = context;

    protected ApplicationDbContext Context { get; }

    protected DbSet<T> Set => Context.Set<T>();

    public virtual Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await Set.AddAsync(entity, cancellationToken);
}
