using FitnessClub.Application.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace FitnessClub.WebApi.Controllers;

[ApiController]
[Route("api/members/{memberId:guid}/notifications")]
public sealed class NotificationsController(NotificationService notifications) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<NotificationDto>> GetForMember(Guid memberId, CancellationToken ct) =>
        notifications.ListForMember(memberId, ct);
}
