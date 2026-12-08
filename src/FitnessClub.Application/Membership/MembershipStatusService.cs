namespace FitnessClub.Application.Membership;

// Статус абонемента для інших контекстів (окремо від MemberService)
public sealed class MembershipStatusService(IMemberRepository members) : IMembershipStatus
{
    public async Task<bool> HasActiveSubscription(Guid memberId, DateOnly date, CancellationToken ct)
    {
        var member = await members.GetById(memberId, ct);
        return member is not null && member.HasActiveSubscription(date);
    }
}
