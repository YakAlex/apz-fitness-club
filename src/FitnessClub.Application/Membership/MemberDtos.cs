namespace FitnessClub.Application.Membership;

// DTO контексту Membership

// Рядок списку учасників: без пошти та історії абонементів
public sealed record MemberListItemDto
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = "";
    public bool HasActiveSubscription { get; init; }
    public DateOnly? ActiveUntil { get; init; }
}

// Картка учасника
public sealed record MemberDetailsDto
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public DateOnly RegisteredOn { get; init; }
    public bool HasActiveSubscription { get; init; }
    public DateOnly? ActiveUntil { get; init; }
    public IReadOnlyList<SubscriptionDto> Subscriptions { get; init; } = [];
}

// Абонемент у картці учасника
public sealed record SubscriptionDto(Guid Id, string Plan, DateOnly StartDate, DateOnly EndDate);
