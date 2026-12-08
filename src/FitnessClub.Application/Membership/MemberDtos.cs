namespace FitnessClub.Application.Membership;

// Дані для відповіді API, без доменної поведінки
public sealed record SubscriptionDto(Guid Id, string Plan, DateOnly StartDate, DateOnly EndDate);

public sealed record MemberDto(
    Guid Id,
    string FullName,
    string Email,
    DateOnly RegisteredOn,
    bool HasActiveSubscription,
    SubscriptionDto[] Subscriptions);
