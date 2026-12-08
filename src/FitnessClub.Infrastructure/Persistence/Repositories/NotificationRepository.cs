using FitnessClub.Application.Notifications;
using FitnessClub.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository(FitnessDbContext db) : EfRepository<Notification>(db), INotificationRepository
{
    protected override IQueryable<Notification> InListOrder(IQueryable<Notification> query) => query.OrderBy(n => n.CreatedAt);

    public async Task<IReadOnlyList<Notification>> ListForMember(Guid memberId, CancellationToken ct) =>
        await InListOrder(Set.AsNoTracking().Where(n => n.MemberId == memberId)).ToListAsync(ct);
}
