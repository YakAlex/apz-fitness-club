namespace FitnessClub.Application.Common.Events;

// Подія — факт, що вже відбувся в системі
public interface IEvent
{
    DateTime OccurredAt { get; }
}
