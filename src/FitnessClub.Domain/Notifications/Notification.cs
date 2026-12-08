using FitnessClub.Domain.Common;

namespace FitnessClub.Domain.Notifications;

// Сповіщення учасника (контекст Notifications)
public sealed class Notification : Entity
{
    public Guid MemberId { get; private set; }
    public string Text { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }

    private Notification() { } // для EF Core

    public Notification(Guid memberId, string? text, DateTime createdAt)
    {
        if (memberId == Guid.Empty)
            throw new DomainRuleException("Потрібен отримувач сповіщення.");
        var value = text?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 500)
            throw new DomainRuleException("Текст сповіщення має містити від 1 до 500 символів.");
        MemberId = memberId;
        Text = value;
        CreatedAt = createdAt;
    }
}
