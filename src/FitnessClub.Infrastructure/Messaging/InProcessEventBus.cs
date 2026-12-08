using FitnessClub.Application.Common.Events;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessClub.Infrastructure.Messaging;

// Шина подій (Singleton). Обробники Scoped, тому для кожної події створюється окрема область DI
public sealed class InProcessEventBus(IServiceScopeFactory scopes) : IEventBus
{
    public async Task Publish<TEvent>(TEvent @event, CancellationToken ct) where TEvent : IEvent
    {
        await using var scope = scopes.CreateAsyncScope();
        foreach (var handler in scope.ServiceProvider.GetServices<IEventHandler<TEvent>>())
            await handler.Handle(@event, ct);
    }
}
