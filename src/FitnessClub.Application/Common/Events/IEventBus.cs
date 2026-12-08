namespace FitnessClub.Application.Common.Events;

// Шина подій: передає подію всім її обробникам
public interface IEventBus
{
    Task Publish<TEvent>(TEvent @event, CancellationToken ct) where TEvent : IEvent;
}
