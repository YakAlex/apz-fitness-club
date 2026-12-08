using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Training.Events;

namespace FitnessClub.Application.Notifications.Handlers;

// Реакція на запис: підтвердження учаснику
public sealed class BookingConfirmationHandler(NotificationService notifications) : IEventHandler<ClassBooked>
{
    public Task Handle(ClassBooked e, CancellationToken ct) =>
        notifications.Send(e.MemberId,
            $"Ви записані на заняття «{e.ClassTitle}» {e.StartsAt:dd.MM.yyyy} о {e.StartsAt:HH:mm}.",
            e.OccurredAt, ct);
}
