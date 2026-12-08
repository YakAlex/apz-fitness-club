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
        // Singleton: системний час
        services.AddSingleton(TimeProvider.System);

        // Scoped: DbContext і все, що працює з ним, — один екземпляр на HTTP-запит
        services.AddDbContext<FitnessDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IMemberStore, SqliteMemberStore>();
        services.AddScoped<IClassStore, SqliteClassStore>();
        services.AddScoped<INotificationStore, SqliteNotificationStore>();
        services.AddScoped<IMembershipGateway, MembershipGateway>(); // залежить від Scoped IMembershipStatus

        // Singleton: шина подій і журнал подій
        services.AddSingleton<IEventBus, InProcessEventBus>();
        services.AddSingleton(typeof(IEventHandler<>), typeof(EventLogHandler<>));
        return services;
    }
}
