using FitnessClub.Application.Common.Persistence;
using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Репозиторій учасників (агрегат Member разом з абонементами)
public interface IMemberRepository : IRepository<Member>
{
    Task<bool> IsEmailTaken(Email email, CancellationToken ct);
}
