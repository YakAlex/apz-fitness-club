using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Application.Membership.Plans;
using FitnessClub.Application.Notifications;
using FitnessClub.Application.Notifications.Handlers;
using FitnessClub.Application.Training;
using FitnessClub.Application.Training.Events;
using FitnessClub.Domain.Membership.Plans;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessClub.Application;

// Реєстрація сервісів шару Application
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Singleton: типи абонементів і каталог не змінюються
        services.AddSingleton<MembershipPlan, MonthlyPlan>();
        services.AddSingleton<MembershipPlan, QuarterlyPlan>();
        services.AddSingleton<MembershipPlan, AnnualPlan>();
        services.AddSingleton<IMembershipPlanCatalog, MembershipPlanCatalog>();

        // Transient: мапери без стану
        services.AddTransient<IMemberMapper, MemberMapper>();
        services.AddTransient<IClassMapper, ClassMapper>();

        // Scoped: сервіси працюють з БД у межах одного запиту
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IMembershipStatus, MembershipStatusService>();
        services.AddScoped<IClassService, ClassService>();

        // Один NotificationService на запит під двома інтерфейсами
        services.AddScoped<NotificationService>();
        services.AddScoped<INotificationSender>(sp => sp.GetRequiredService<NotificationService>());
        services.AddScoped<INotificationReader>(sp => sp.GetRequiredService<NotificationService>());

        // Scoped: обробники подій
        services.AddScoped<IEventHandler<MemberRegistered>, WelcomeNotificationHandler>();
        services.AddScoped<IEventHandler<SubscriptionPurchased>, SubscriptionNotificationHandler>();
        services.AddScoped<IEventHandler<ClassBooked>, BookingConfirmationHandler>();
        services.AddScoped<IEventHandler<BookingCancelled>, BookingCancelledHandler>();
        return services;
    }
}
