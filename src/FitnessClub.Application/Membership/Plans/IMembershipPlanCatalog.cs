using FitnessClub.Domain.Membership.Plans;

namespace FitnessClub.Application.Membership.Plans;

// Каталог типів абонементів
public interface IMembershipPlanCatalog
{
    IReadOnlyCollection<string> Codes { get; }

    // Повертає тип за кодом (без урахування регістру) або кидає DomainRuleException
    MembershipPlan Get(string? code);
}
