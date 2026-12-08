using FitnessClub.Application.Common.Events;

namespace FitnessClub.Application.Membership.Events;

// Учасник оформив абонемент
public sealed record SubscriptionPurchased(
    Guid MemberId,
    string Plan,
    DateOnly StartDate,
    DateOnly EndDate,
    DateTime OccurredAt) : IEvent;
