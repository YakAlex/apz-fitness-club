using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Membership;

// Value Object: ім'я учасника, незмінне, порівнюється за значенням
public sealed record PersonName
{
    public string Value { get; }

    public PersonName(string? value)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length < 2 || text.Length > 100)
            throw new DomainRuleException("Ім'я учасника має містити від 2 до 100 символів.");
        Value = text;
    }

    public override string ToString() => Value;
}
