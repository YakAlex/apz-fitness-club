using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership;
using FitnessClub.Application.Notifications;
using FitnessClub.Application.Training;
using FitnessClub.Infrastructure.Integration;
using FitnessClub.Infrastructure.Messaging;
using FitnessClub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessClub.Infrastructure;

// Реєстрація реалізацій з Infrastructure
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FitnessDbContext>(o => o.UseSqlite(connectionString));
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IMemberStore, SqliteMemberStore>();
        services.AddScoped<IClassStore, SqliteClassStore>();
        services.AddScoped<INotificationStore, SqliteNotificationStore>();
        services.AddScoped<IMembershipGateway, MembershipGateway>();

        // Шина подій і журнал усіх подій
        services.AddScoped<IEventBus, InProcessEventBus>();
        services.AddScoped(typeof(IEventHandler<>), typeof(EventLogHandler<>));
        return services;
    }
}
