using FitnessClub.Domain.Membership;

namespace FitnessClub.Application.Membership;

// Перетворення Member на DTO
public static class MemberMapper
{
    public static MemberDto ToDto(Member member, DateOnly today) => new(
        member.Id,
        member.Name.Value,
        member.Email.Value,
        member.RegisteredOn,
        member.HasActiveSubscription(today),
        member.Subscriptions.OrderBy(s => s.StartDate)
            .Select(s => new SubscriptionDto(s.Id, s.Plan, s.StartDate, s.EndDate)).ToArray());
}
