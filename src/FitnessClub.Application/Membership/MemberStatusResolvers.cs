using AutoMapper;
using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Статус абонемента на сьогодні (дата з TimeProvider)
public sealed class HasActiveSubscriptionResolver(TimeProvider clock) : IValueResolver<Member, object, bool>
{
    public bool Resolve(Member source, object destination, bool destMember, ResolutionContext context) =>
        source.HasActiveSubscription(clock.Today());
}

// Дата закінчення абонемента, чинного сьогодні; null, якщо такого немає
public sealed class ActiveUntilResolver(TimeProvider clock) : IValueResolver<Member, object, DateOnly?>
{
    public DateOnly? Resolve(Member source, object destination, DateOnly? destMember, ResolutionContext context)
    {
        var today = clock.Today();
        return source.Subscriptions.FirstOrDefault(s => s.IsActiveOn(today))?.EndDate;
    }
}

internal static class ClockExtensions
{
    public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
