using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Entities;
using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LusakaBusTerminus.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext, IUnitOfWork
{
    private readonly IDomainEventDispatcher _domainEventDispatcher;
    private bool _isDispatching;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IDomainEventDispatcher domainEventDispatcher) : base(options)
    {
        _domainEventDispatcher = domainEventDispatcher;
    }

    // DbSets for aggregate roots only. Child entities (RefreshToken, BusDocument, TripSeat, Ticket, Payment,
    // BayAllocation, ParcelStatusHistory) are reached through their root; use Set<T>() inside Infrastructure if ever needed.
    public DbSet<User> Users => Set<User>();
    public DbSet<Operator> Operators => Set<Operator>();
    public DbSet<Bus> Buses => Set<Bus>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Conductor> Conductors => Set<Conductor>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<LoadingBay> LoadingBays => Set<LoadingBay>();
    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    // ---------------------------------------------------------------------------------------------
    // Saving + domain events
    // ---------------------------------------------------------------------------------------------

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampAuditFields();

        var result = await base.SaveChangesAsync(cancellationToken);

        await DispatchDomainEventsAsync(cancellationToken);

        return result;
    }

    // Synchronous saves would skip event dispatching, so they are blocked on purpose.
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Use SaveChangesAsync so domain events are dispatched.");

    /// <summary>
    /// Runs the action in a single transaction. The action may be retried by the SQL Server retry strategy,
    /// so it should do its work through tracked entities rather than side effects such as sending an SMS.
    /// Domain events fire after each SaveChangesAsync inside the action, i.e. before the transaction commits,
    /// so handlers that call external services should queue the work (e.g. write a Notification row) instead.
    /// </summary>
    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await action(cancellationToken); // already inside a transaction, join it
            return;
        }

        var strategy = Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            await action(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    private void StampAuditFields()
    {
        // CreatedAt is set by the entity constructor. CreatedBy/UpdatedBy need the current user,
        // which will be added when the Application layer exposes one.
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>().Where(e => e.State == EntityState.Modified))
            entry.Entity.UpdatedAt = now;
    }

    /// <summary>
    /// After a successful save: hand the raised events to the dispatcher, then clear them from the entities.
    /// Loops because handlers may change other entities that raise further events. A save made by a handler
    /// does not start a second dispatch (_isDispatching); its events are picked up by the next loop pass.
    /// </summary>
    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        if (_isDispatching) return;
        _isDispatching = true;

        try
        {
            while (true)
            {
                var entities = ChangeTracker.Entries<BaseEntity>()
                    .Select(e => e.Entity)
                    .Where(e => e.DomainEvents.Count > 0)
                    .ToList();

                if (entities.Count == 0) break;

                var events = entities.SelectMany(e => e.DomainEvents).ToList();

                await _domainEventDispatcher.DispatchAsync(events, cancellationToken);

                foreach (var entity in entities)
                    entity.ClearDomainEvents();
            }
        }
        finally
        {
            _isDispatching = false;
        }
    }
}
