namespace FitnessClub.Application.Membership;

// Статус абонемента для інших контекстів (окремо від MemberService)
public sealed class MembershipStatusService(IMemberStore store) : IMembershipStatus
{
    public async Task<bool> HasActiveSubscription(Guid memberId, DateOnly date, CancellationToken ct)
    {
        var member = await store.Find(memberId, ct);
        return member is not null && member.HasActiveSubscription(date);
    }
}
