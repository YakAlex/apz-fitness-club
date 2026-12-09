using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Application.Membership.Plans;
using FitnessClub.Application.Notifications;
using FitnessClub.Application.Notifications.Handlers;
using FitnessClub.Application.Training;
using FitnessClub.Application.Training.Events;
using FitnessClub.Domain.Membership.Plans;
using FluentValidation;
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

        // AutoMapper: профілі та резолвери з цієї збірки
        services.AddAutoMapper(_ => { }, typeof(DependencyInjection).Assembly);

        // FluentValidation: усі валідатори команд з цієї збірки (Scoped)
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Scoped: сервіси працюють з БД у межах одного запиту
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IMembershipStatus, MembershipStatusService>();
        services.AddScoped<ClassService>();
        services.AddScoped<IClassService, CachedClassService>(); // читання занять через кеш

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
