using FitnessClub.Application.Common;
using FitnessClub.Application.Training;
using FitnessClub.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence;

// Реалізація IClassStore через EF Core
public sealed class SqliteClassStore(FitnessDbContext db) : IClassStore
{
    public async Task<IReadOnlyList<GroupClass>> List(CancellationToken ct) =>
        await db.Classes.Include(c => c.Bookings).AsNoTracking().OrderBy(c => c.StartsAt).ToListAsync(ct);

    public Task<GroupClass?> Find(Guid id, CancellationToken ct) =>
        db.Classes.Include(c => c.Bookings).SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task Add(GroupClass groupClass, CancellationToken ct)
    {
        db.Classes.Add(groupClass);
        return Task.CompletedTask;
    }

    public async Task Save(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        // Специфічний виняток EF перетворюємо на виняток Application
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Заняття одночасно змінилося. Оновіть дані та повторіть запит.");
        }
    }
}
