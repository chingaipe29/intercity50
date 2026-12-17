using System.Reflection;
using System.Runtime.ExceptionServices;
using LusakaBusTerminus.Domain.Events;
using Microsoft.Extensions.DependencyInjection;

namespace LusakaBusTerminus.Infrastructure.Events;

/// <summary>
/// Resolves every IDomainEventHandler&lt;TEvent&gt; registered in DI for each event and calls it in order.
/// Takes IServiceProvider (not the handlers) so handlers can depend on repositories / IUnitOfWork
/// without creating a circular dependency with ApplicationDbContext.
/// </summary>
public sealed class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;

    public DomainEventDispatcher(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            var handleMethod = handlerType.GetMethod("HandleAsync")!;

            foreach (var handler in _serviceProvider.GetServices(handlerType))
            {
                try
                {
                    await (Task)handleMethod.Invoke(handler, new object[] { domainEvent, cancellationToken })!;
                }
                catch (TargetInvocationException ex) when (ex.InnerException is not null)
                {
                    // Surface the handler's real exception, not the reflection wrapper
                    ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                }
            }
        }
    }
}
