using FitnessClub.Domain.Common;
using FitnessClub.Domain.Membership.Plans;

namespace FitnessClub.Application.Membership.Plans;

// Каталог отримує всі зареєстровані типи абонементів
public sealed class MembershipPlanCatalog : IMembershipPlanCatalog
{
    private readonly Dictionary<string, MembershipPlan> _plans;

    public MembershipPlanCatalog(IEnumerable<MembershipPlan> plans)
    {
        _plans = plans.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);
        Codes = _plans.Keys.ToArray();
    }

    public IReadOnlyCollection<string> Codes { get; }

    public MembershipPlan Get(string? code) =>
        code is not null && _plans.TryGetValue(code.Trim(), out var plan)
            ? plan
            : throw new DomainRuleException($"Невідомий тип абонемента. Допустимі: {string.Join(", ", Codes)}.");
}
