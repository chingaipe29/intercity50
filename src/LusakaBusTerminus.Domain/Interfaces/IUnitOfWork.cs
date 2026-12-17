namespace LusakaBusTerminus.Domain.Interfaces;

public interface IUnitOfWork
{
    /// <summary>Persists all changes, then dispatches the domain events raised by the saved entities.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs <paramref name="action"/> in one database transaction (e.g. confirm booking + notify + save).</summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
