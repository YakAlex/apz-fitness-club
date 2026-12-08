namespace FitnessClub.Domain.Membership.Plans;

// Тип абонемента: сам визначає свій термін дії
public abstract class MembershipPlan
{
    protected MembershipPlan(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Код типу абонемента обов'язковий.", nameof(code));
        Code = code;
    }

    // Код типу (зберігається в БД)
    public string Code { get; }

    // Останній день дії абонемента; кінець не може бути раніше за початок
    public DateOnly EndDateFor(DateOnly startDate)
    {
        var endDate = CalculateEndDate(startDate);
        if (endDate < startDate)
            throw new InvalidOperationException($"Тип абонемента {Code} порушує контракт: кінець раніше за початок.");
        return endDate;
    }

    protected abstract DateOnly CalculateEndDate(DateOnly startDate);

    public override string ToString() => Code;
}
