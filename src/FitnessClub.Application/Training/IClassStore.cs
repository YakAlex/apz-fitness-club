using FitnessClub.Domain.Training;

namespace FitnessClub.Application.Training;

// Контракт збереження групових занять
public interface IClassStore
{
    Task<IReadOnlyList<GroupClass>> List(CancellationToken ct);
    Task<GroupClass?> Find(Guid id, CancellationToken ct);
    Task Add(GroupClass groupClass, CancellationToken ct);
    Task Save(CancellationToken ct);
}
