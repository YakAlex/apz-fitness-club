using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Training.Events;

namespace FitnessClub.Application.Notifications.Handlers;

// Реакція на скасування: сповіщення учаснику
public sealed class BookingCancelledHandler(NotificationService notifications) : IEventHandler<BookingCancelled>
{
    public Task Handle(BookingCancelled e, CancellationToken ct) =>
        notifications.Send(e.MemberId,
            $"Запис на заняття «{e.ClassTitle}» {e.StartsAt:dd.MM.yyyy} о {e.StartsAt:HH:mm} скасовано.",
            e.OccurredAt, ct);
}
