using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Training;

// Value Object: назва групового заняття
public sealed record ClassTitle
{
    public string Value { get; }

    public ClassTitle(string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 80)
            throw new DomainRuleException("Назва заняття має містити від 1 до 80 символів.");
        Value = text;
    }

    public override string ToString() => Value;
}
