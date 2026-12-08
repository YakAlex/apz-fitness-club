using AutoMapper;
using FitnessClub.Application.Common.Persistence;
using FitnessClub.Domain.Notifications;

namespace FitnessClub.Application.Notifications;

// Сценарії контексту Notifications
public sealed class NotificationService(INotificationRepository notifications, IUnitOfWork unitOfWork, IMapper mapper) : INotificationSender, INotificationReader
{
    public async Task<IReadOnlyList<NotificationDto>> ListForMember(Guid memberId, CancellationToken ct = default) =>
        mapper.Map<IReadOnlyList<NotificationDto>>(await notifications.ListForMember(memberId, ct));

    public async Task Send(Guid memberId, string text, DateTime createdAt, CancellationToken ct)
    {
        await notifications.Add(new Notification(memberId, text, createdAt), ct);
        await unitOfWork.SaveChanges(ct);
    }
}
