using FitnessClub.Application.Common.Events;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessClub.Infrastructure.Messaging;

// Шина подій у межах процесу: знаходить у контейнері всі обробники події та викликає їх по черзі.
public sealed class InProcessEventBus(IServiceProvider services) : IEventBus
{
    public async Task Publish<TEvent>(TEvent @event, CancellationToken ct) where TEvent : IEvent
    {
        foreach (var handler in services.GetServices<IEventHandler<TEvent>>())
            await handler.Handle(@event, ct);
    }
}
