using FitnessClub.Domain.Notifications;

namespace FitnessClub.Application.Notifications;

// Контракт збереження сповіщень
public interface INotificationStore
{
    Task<IReadOnlyList<Notification>> ListForMember(Guid memberId, CancellationToken ct);
    Task Add(Notification notification, CancellationToken ct);
    Task Save(CancellationToken ct);
}
