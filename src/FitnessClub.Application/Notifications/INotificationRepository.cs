using FitnessClub.Application.Common.Persistence;
using FitnessClub.Domain.Notifications;

namespace FitnessClub.Application.Notifications;

// Репозиторій сповіщень
public interface INotificationRepository : IRepository<Notification>
{
    Task<IReadOnlyList<Notification>> ListForMember(Guid memberId, CancellationToken ct);
}
