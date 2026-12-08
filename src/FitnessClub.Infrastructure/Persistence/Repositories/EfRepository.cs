using FitnessClub.Application.Common.Persistence;
using FitnessClub.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence.Repositories;

// Спільна реалізація репозиторію на EF Core
public abstract class EfRepository<TAggregate>(FitnessDbContext db) : IRepository<TAggregate>
    where TAggregate : Entity
{
    protected DbSet<TAggregate> Set { get; } = db.Set<TAggregate>();

    // Агрегат завантажується повністю, разом із внутрішніми сутностями
    protected virtual IQueryable<TAggregate> Aggregate => Set;

    protected virtual IQueryable<TAggregate> InListOrder(IQueryable<TAggregate> query) => query;

    public Task<TAggregate?> GetById(Guid id, CancellationToken ct) =>
        Aggregate.SingleOrDefaultAsync(a => a.Id == id, ct);

    // Список лише для читання: без відстеження змін
    public async Task<IReadOnlyList<TAggregate>> List(CancellationToken ct) =>
        await InListOrder(Aggregate.AsNoTracking()).ToListAsync(ct);

    public Task Add(TAggregate aggregate, CancellationToken ct)
    {
        Set.Add(aggregate);
        return Task.CompletedTask;
    }
}
