using FitnessClub.Domain.Common;
using FitnessClub.Domain.Membership.Plans;

namespace FitnessClub.Domain.Membership;

// Корінь агрегату контексту Membership: учасник клубу та його абонементи
public sealed class Member : Entity
{
    private readonly List<Subscription> _subscriptions = [];

    public PersonName Name { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public DateOnly RegisteredOn { get; private set; }

    // Колекцію змінює лише сам агрегат
    public IReadOnlyCollection<Subscription> Subscriptions => _subscriptions.AsReadOnly();

    private Member() { } // для EF Core

    public Member(PersonName name, Email email, DateOnly registeredOn)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Email = email ?? throw new ArgumentNullException(nameof(email));
        RegisteredOn = registeredOn;
    }

    // Оформлення абонемента з перевіркою правил
    public Subscription BuySubscription(MembershipPlan plan, DateOnly startDate, DateOnly today)
    {
        if (plan is null)
            throw new DomainRuleException("Невідомий тип абонемента.");
        if (startDate < today)
            throw new DomainRuleException("Абонемент не можна оформити заднім числом.");

        // Термін дії визначає тип абонемента
        var endDate = plan.EndDateFor(startDate);
        if (_subscriptions.Any(s => s.Overlaps(startDate, endDate)))
            throw new DomainRuleException("Новий абонемент перетинається з уже оформленим.");

        var subscription = new Subscription(plan.Code, startDate, endDate);
        _subscriptions.Add(subscription);
        return subscription;
    }

    public bool HasActiveSubscription(DateOnly date) => _subscriptions.Any(s => s.IsActiveOn(date));
}
