using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Membership;

// Абонемент учасника. Частина агрегату Member, створюється лише через Member.BuySubscription
public sealed class Subscription : Entity
{
    public MembershipPlan Plan { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }

    private Subscription() { } // для EF Core

    internal Subscription(MembershipPlan plan, DateOnly startDate)
    {
        Plan = plan;
        StartDate = startDate;
        EndDate = CalculateEnd(plan, startDate);
    }

    // Останній день дії: початок + N місяців - 1 день
    internal static DateOnly CalculateEnd(MembershipPlan plan, DateOnly start) =>
        start.AddMonths((int)plan).AddDays(-1);

    public bool IsActiveOn(DateOnly date) => date >= StartDate && date <= EndDate;

    internal bool Overlaps(DateOnly start, DateOnly end) => start <= EndDate && end >= StartDate;
}
