using FitnessClub.Application.Membership;
using FitnessClub.Application.Training;

namespace FitnessClub.Infrastructure.Integration;

// Адаптер між контекстами Training і Membership
public sealed class MembershipGateway(IMembershipStatus membership) : IMembershipGateway
{
    public Task<bool> CanAttend(Guid memberId, DateOnly classDate, CancellationToken ct) =>
        membership.HasActiveSubscription(memberId, classDate, ct);
}
