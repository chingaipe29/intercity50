using LusakaBusTerminus.Domain.Events;
using LusakaBusTerminus.Domain.Interfaces;
using LusakaBusTerminus.Domain.Interfaces.Repositories;
using LusakaBusTerminus.Infrastructure.Events;
using LusakaBusTerminus.Infrastructure.Persistence;
using LusakaBusTerminus.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LusakaBusTerminus.Infrastructure;

public static class DependencyInjection
{
    /// <summary>In Program.cs: builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default")!);</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        // One DbContext instance per request serves as both the DbContext and the unit of work
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        // One repository per aggregate root
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOperatorRepository, OperatorRepository>();
        services.AddScoped<IBusRepository, BusRepository>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<IConductorRepository, ConductorRepository>();
        services.AddScoped<IRouteRepository, RouteRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<ILoadingBayRepository, LoadingBayRepository>();
        services.AddScoped<IParcelRepository, ParcelRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();

        return services;
    }
}
