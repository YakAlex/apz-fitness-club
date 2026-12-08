namespace FitnessClub.Application.Common.Events;

// Обробник однієї події
public interface IEventHandler<in TEvent> where TEvent : IEvent
{
    Task Handle(TEvent @event, CancellationToken ct);
}
