using Enyim.Caching.Configuration;
using FitnessClub.Application.Common.Caching;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Common.Persistence;
using FitnessClub.Application.Membership;
using FitnessClub.Application.Notifications;
using FitnessClub.Application.Training;
using FitnessClub.Infrastructure.Caching;
using FitnessClub.Infrastructure.Integration;
using FitnessClub.Infrastructure.Messaging;
using FitnessClub.Infrastructure.Persistence;
using FitnessClub.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessClub.Infrastructure;

// Реєстрація реалізацій з Infrastructure
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString,
        string memcachedHost = "127.0.0.1", int memcachedPort = 11211)
    {
        // Singleton: системний час
        services.AddSingleton(TimeProvider.System);

        // Scoped: DbContext, репозиторії та Unit of Work — один екземпляр на запит
        services.AddDbContext<FitnessDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IGroupClassRepository, GroupClassRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IMembershipGateway, MembershipGateway>(); // залежить від Scoped IMembershipStatus

        // Singleton: шина подій і журнал подій
        services.AddSingleton<IEventBus, InProcessEventBus>();
        services.AddSingleton(typeof(IEventHandler<>), typeof(EventLogHandler<>));

        // Distributed-кеш: клієнт Memcached (Singleton) і обгортка над ним.
        // Короткі тайм-аути, щоб при недоступному сервері кешу запит швидко йшов у БД
        services.AddEnyimMemcached(o =>
        {
            o.AddServer(memcachedHost, memcachedPort);
            o.SocketPool = new SocketPoolOptions
            {
                MinPoolSize = 1,
                ConnectionTimeout = TimeSpan.FromSeconds(1),
                ReceiveTimeout = TimeSpan.FromSeconds(1),
                DeadTimeout = TimeSpan.FromSeconds(30)
            };
        });
        services.AddSingleton<ICacheStore, MemcachedCacheStore>();
        return services;
    }
}
