namespace FitnessClub.Domain.Membership.Plans;

// Абонементи на календарні місяці: останній день = початок + N місяців - 1 день
public abstract class MonthBasedPlan : MembershipPlan
{
    protected MonthBasedPlan(string code, int months) : base(code)
    {
        if (months < 1)
            throw new ArgumentOutOfRangeException(nameof(months), "Тривалість має бути щонайменше 1 місяць.");
        Months = months;
    }

    public int Months { get; }

    protected override DateOnly CalculateEndDate(DateOnly startDate) => startDate.AddMonths(Months).AddDays(-1);
}

public sealed class MonthlyPlan() : MonthBasedPlan("Monthly", 1);

public sealed class QuarterlyPlan() : MonthBasedPlan("Quarterly", 3);

public sealed class AnnualPlan() : MonthBasedPlan("Annual", 12);
