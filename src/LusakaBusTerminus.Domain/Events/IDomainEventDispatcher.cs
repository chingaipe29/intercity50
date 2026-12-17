namespace LusakaBusTerminus.Domain.Events;

/// <summary>
/// Implemented in Infrastructure. The DbContext/UnitOfWork collects events from tracked entities
/// (BaseEntity.DomainEvents), saves, then calls this, then clears the events.
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}

public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken = default);
}
