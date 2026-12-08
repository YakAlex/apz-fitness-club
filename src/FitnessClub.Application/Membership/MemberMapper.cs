using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Перетворення Member на DTO
public sealed class MemberMapper(TimeProvider clock) : IMemberMapper
{
    public MemberDto ToDto(Member member)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        return new MemberDto(
            member.Id,
            member.Name.Value,
            member.Email.Value,
            member.RegisteredOn,
            member.HasActiveSubscription(today),
            member.Subscriptions.OrderBy(s => s.StartDate)
                .Select(s => new SubscriptionDto(s.Id, s.Plan, s.StartDate, s.EndDate)).ToArray());
    }
}
