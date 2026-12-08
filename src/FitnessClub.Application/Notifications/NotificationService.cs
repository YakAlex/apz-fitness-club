using FitnessClub.Application.Common.Persistence;
using FitnessClub.Domain.Notifications;

namespace FitnessClub.Application.Notifications;

// Сценарії контексту Notifications
public sealed class NotificationService(INotificationRepository notifications, IUnitOfWork unitOfWork) : INotificationSender, INotificationReader
{
    public async Task<IReadOnlyList<NotificationDto>> ListForMember(Guid memberId, CancellationToken ct = default) =>
        (await notifications.ListForMember(memberId, ct)).Select(n => new NotificationDto(n.Id, n.Text, n.CreatedAt)).ToArray();

    public async Task Send(Guid memberId, string text, DateTime createdAt, CancellationToken ct)
    {
        await notifications.Add(new Notification(memberId, text, createdAt), ct);
        await unitOfWork.SaveChanges(ct);
    }
}
