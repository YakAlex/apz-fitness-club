using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Збереження учасників (реалізація в Infrastructure)
public interface IMemberStore
{
    Task<IReadOnlyList<Member>> List(CancellationToken ct);
    Task<Member?> Find(Guid id, CancellationToken ct);
    Task<bool> EmailExists(string email, CancellationToken ct);
    Task Add(Member member, CancellationToken ct);
    Task Save(CancellationToken ct);
}
