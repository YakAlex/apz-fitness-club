using FitnessClub.Domain.Notifications;

namespace FitnessClub.Application.Notifications;

// Сценарії контексту Notifications
public sealed class NotificationService(INotificationStore store) : INotificationSender, INotificationReader
{
    public async Task<IReadOnlyList<NotificationDto>> ListForMember(Guid memberId, CancellationToken ct = default) =>
        (await store.ListForMember(memberId, ct)).Select(n => new NotificationDto(n.Id, n.Text, n.CreatedAt)).ToArray();

    public async Task Send(Guid memberId, string text, DateTime createdAt, CancellationToken ct)
    {
        await store.Add(new Notification(memberId, text, createdAt), ct);
        await store.Save(ct);
    }
}
