using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Membership;

// Value Object: електронна пошта, зберігається в нижньому регістрі
public sealed record Email
{
    public string Value { get; }

    public Email(string? value)
    {
        var text = value?.Trim().ToLowerInvariant();
        var at = text?.IndexOf('@') ?? -1;
        if (string.IsNullOrEmpty(text) || text.Length > 100 || at < 1 || at != text.LastIndexOf('@')
            || !text[(at + 1)..].Contains('.'))
            throw new DomainRuleException("Некоректна електронна пошта.");
        Value = text;
    }

    public override string ToString() => Value;
}
