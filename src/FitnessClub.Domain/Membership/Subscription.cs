using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Membership;

// Абонемент учасника. Частина агрегату Member, створюється лише через Member.BuySubscription
public sealed class Subscription : Entity
{
    public string Plan { get; private set; } = null!; // код типу абонемента
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }

    private Subscription() { } // для EF Core

    internal Subscription(string plan, DateOnly startDate, DateOnly endDate)
    {
        Plan = plan;
        StartDate = startDate;
        EndDate = endDate;
    }

    public bool IsActiveOn(DateOnly date) => date >= StartDate && date <= EndDate;

    internal bool Overlaps(DateOnly start, DateOnly end) => start <= EndDate && end >= StartDate;
}
