namespace FitnessClub.Application.Notifications;

// Надсилання сповіщення (для обробників подій)
public interface INotificationSender
{
    Task Send(Guid memberId, string text, DateTime createdAt, CancellationToken ct);
}
