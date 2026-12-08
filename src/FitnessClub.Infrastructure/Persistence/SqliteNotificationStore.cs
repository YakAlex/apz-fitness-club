using FitnessClub.Application.Notifications;
using FitnessClub.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence;

// Реалізація INotificationStore через EF Core
public sealed class SqliteNotificationStore(FitnessDbContext db) : INotificationStore
{
    public async Task<IReadOnlyList<Notification>> ListForMember(Guid memberId, CancellationToken ct) =>
        await db.Notifications.AsNoTracking().Where(n => n.MemberId == memberId)
            .OrderBy(n => n.CreatedAt).ToListAsync(ct);

    public Task Add(Notification notification, CancellationToken ct)
    {
        db.Notifications.Add(notification);
        return Task.CompletedTask;
    }

    public Task Save(CancellationToken ct) => db.SaveChangesAsync(ct);
}
