using FitnessClub.Domain.Common;

namespace FitnessClub.Application.Common.Persistence;

// Загальний репозиторій агрегату
// Зміни зберігає IUnitOfWork
public interface IRepository<TAggregate> where TAggregate : Entity
{
    Task<TAggregate?> GetById(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TAggregate>> List(CancellationToken ct);
    Task Add(TAggregate aggregate, CancellationToken ct);
}
