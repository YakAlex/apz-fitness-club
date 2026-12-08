using FitnessClub.Application.Common.Events;

namespace FitnessClub.Application.Training.Events;

// Учасник записався на групове заняття
public sealed record ClassBooked(
    Guid ClassId,
    string ClassTitle,
    DateTime StartsAt,
    Guid MemberId,
    int FreePlaces,
    DateTime OccurredAt) : IEvent;
