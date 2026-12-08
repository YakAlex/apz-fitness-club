namespace FitnessClub.Application.Notifications;

// Читання сповіщень учасника (для контролера)
public interface INotificationReader
{
    Task<IReadOnlyList<NotificationDto>> ListForMember(Guid memberId, CancellationToken ct = default);
}
