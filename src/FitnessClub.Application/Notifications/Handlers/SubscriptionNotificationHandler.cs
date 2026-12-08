using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership.Events;

namespace FitnessClub.Application.Notifications.Handlers;

// Реакція на оформлення абонемента: сповіщення з терміном дії
public sealed class SubscriptionNotificationHandler(INotificationSender notifications) : IEventHandler<SubscriptionPurchased>
{
    public Task Handle(SubscriptionPurchased e, CancellationToken ct) =>
        notifications.Send(e.MemberId,
            $"Абонемент {e.Plan} оформлено: діє з {e.StartDate:dd.MM.yyyy} до {e.EndDate:dd.MM.yyyy}.",
            e.OccurredAt, ct);
}
