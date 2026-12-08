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
        // Типи абонементів
        services.AddSingleton<MembershipPlan, MonthlyPlan>();
        services.AddSingleton<MembershipPlan, QuarterlyPlan>();
        services.AddSingleton<MembershipPlan, AnnualPlan>();
        services.AddSingleton<IMembershipPlanCatalog, MembershipPlanCatalog>();

        // Контекст Membership
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IMembershipStatus, MembershipStatusService>();

        // Контекст Training
        services.AddScoped<IClassService, ClassService>();

        // Контекст Notifications
        services.AddScoped<INotificationSender, NotificationService>();
        services.AddScoped<INotificationReader, NotificationService>();
        services.AddScoped<IEventHandler<MemberRegistered>, WelcomeNotificationHandler>();
        services.AddScoped<IEventHandler<SubscriptionPurchased>, SubscriptionNotificationHandler>();
        services.AddScoped<IEventHandler<ClassBooked>, BookingConfirmationHandler>();
        services.AddScoped<IEventHandler<BookingCancelled>, BookingCancelledHandler>();
        return services;
    }
}
