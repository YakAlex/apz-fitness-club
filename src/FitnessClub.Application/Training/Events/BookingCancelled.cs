using FitnessClub.Application.Common.Events;

namespace FitnessClub.Application.Training.Events;

// Учасник скасував запис на заняття
public sealed record BookingCancelled(
    Guid ClassId,
    string ClassTitle,
    DateTime StartsAt,
    Guid MemberId,
    DateTime OccurredAt) : IEvent;
