using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership.Events;

namespace FitnessClub.Application.Notifications.Handlers;

// Реакція на реєстрацію: привітальне сповіщення новому учаснику
public sealed class WelcomeNotificationHandler(NotificationService notifications) : IEventHandler<MemberRegistered>
{
    public Task Handle(MemberRegistered e, CancellationToken ct) =>
        notifications.Send(e.MemberId,
            $"Вітаємо у фітнес-клубі, {e.FullName}! Оформіть абонемент, щоб записуватися на групові заняття.",
            e.OccurredAt, ct);
}
