using AutoMapper;
using FitnessClub.Domain.Notifications;

namespace FitnessClub.Application.Notifications;

// Усі поля збігаються за іменами
public sealed class NotificationsProfile : Profile
{
    public NotificationsProfile()
    {
        CreateMap<Notification, NotificationDto>();
    }
}
